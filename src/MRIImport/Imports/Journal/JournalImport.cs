using System.Globalization;
using Dapper;
using Microsoft.Data.SqlClient;
using MRIImport.Shared;

namespace MRIImport.Imports.Journal;

/// <summary>
/// GL journal entries into JOURNAL. Each distinct REF in the file becomes one journal entry with
/// a new REF number from MRISEQ 'JOURNAL'. Every REF must balance to zero.
/// </summary>
public sealed class JournalImport(Database database)
{
    public async Task<ImportResult> RunAsync(ImportRequest request)
    {
        var rows = SpreadsheetReader.Read<JournalRow>(request.FilePath);
        foreach (var row in rows)
            Normalize(row);

        await using var cn = await database.OpenAsync(request.Database);

        var errors = Validate(rows, await LoadLookupsAsync(cn));
        if (errors.Count > 0)
            return ImportResult.Invalid(errors);

        var (entryCount, firstRef) = await SaveAsync(cn, rows, request.UserId);
        return ImportResult.Ok(
            $"{rows.Count} rows imported into {entryCount} journal {Text.Plural(entryCount, "entry", "entries")}. " +
            $"The {Text.Plural(entryCount, "", "first ")}reference number is {firstRef}.");
    }

    // ── 1. Normalise ─────────────────────────────────────────────────────────

    internal static void Normalize(JournalRow r)
    {
        r.ENTITYID = (r.ENTITYID ?? string.Empty).PadLeft(5, '0').ToUpperInvariant();
        r.ACCTNUM = (r.ACCTNUM ?? string.Empty).ToUpperInvariant();
        r.JOBCODE = r.JOBCODE.IsBlank() ? r.JOBCODE : r.JOBCODE!.ToUpperInvariant();
        r.BASIS = (r.BASIS ?? string.Empty).ToUpperInvariant();
        r.SOURCE = (r.SOURCE ?? string.Empty).ToUpperInvariant();
        r.REF = (r.REF ?? string.Empty).ToUpperInvariant();
    }

    // ── 2. Look-up data ──────────────────────────────────────────────────────

    internal sealed class Entity
    {
        public string? ENTITYID { get; set; }
        public string? CURPED { get; set; }   // current (first open) period, YYYYMM
        public string? MAXPD { get; set; }    // last open period, YYYYMM
    }

    internal sealed class Account
    {
        public string? ACCTNUM { get; set; }
        public string? JCREQ { get; set; }    // 'Y' if a job code is required
    }

    internal sealed record Lookups(
        IReadOnlyDictionary<string, Entity> Entities,
        IReadOnlyDictionary<string, Account> Accounts,
        IReadOnlySet<string> Departments,
        IReadOnlySet<string> Jobs,
        IReadOnlySet<string> Bases);

    private static async Task<Lookups> LoadLookupsAsync(SqlConnection cn)
    {
        var entities = await cn.QueryAsync<Entity>("""
            SELECT RTRIM(ENTITYID) ENTITYID
                  ,CURPED
                  ,dbo.udf_NewPeriod(curped, ISNULL(maxopen, 4)) MAXPD
            FROM   ENTITY (NOLOCK)
            """);

        var accounts = await cn.QueryAsync<Account>("""
            SELECT UPPER(RTRIM(ACCTNUM)) ACCTNUM
                  ,ISNULL(JCREQ,'N')     JCREQ
            FROM   GACC (NOLOCK)
            WHERE  TYPE   IN ('B','C','I')
            AND    ACTIVE = 'Y'
            """);

        return new Lookups(
            entities.Where(e => e.ENTITYID is not null).DistinctBy(e => e.ENTITYID).ToDictionary(e => e.ENTITYID!),
            accounts.Where(a => a.ACCTNUM is not null).DistinctBy(a => a.ACCTNUM).ToDictionary(a => a.ACCTNUM!),
            await Database.QueryCodesAsync(cn, "SELECT RTRIM(DEPARTMENT) FROM GDEP"),
            await Database.QueryCodesAsync(cn, "SELECT RTRIM(JOBCODE) FROM GJOB (NOLOCK) WHERE JACTIVE = 'Y'"),
            await Database.QueryCodesAsync(cn, "SELECT RTRIM(BASIS) FROM BTYP (NOLOCK)"));
    }

    // ── 3. Validate ──────────────────────────────────────────────────────────

    internal static ImportErrors Validate(IReadOnlyList<JournalRow> rows, Lookups lookups)
    {
        var errors = new ImportErrors();

        foreach (var j in rows)
        {
            var account = j.ACCTNUM is null ? null : lookups.Accounts.GetValueOrDefault(j.ACCTNUM);
            if (account is null)
                errors.Add(j, $"Account number '{j.ACCTNUM}' is invalid or inactive.");

            if (account?.JCREQ == "Y" && j.JOBCODE.IsBlank())
                errors.Add(j, $"A job code is required for account '{j.ACCTNUM}'.");

            var entity = j.ENTITYID is null ? null : lookups.Entities.GetValueOrDefault(j.ENTITYID);
            if (entity is null)
                errors.Add(j, $"Entity '{j.ENTITYID}' is invalid.");

            if (!j.JOBCODE.IsBlank() && !j.JOBCODE.In(lookups.Jobs))
                errors.Add(j, $"Job code '{j.JOBCODE}' is invalid or inactive.");

            if (!j.DEPARTMENT.In(lookups.Departments))
                errors.Add(j, $"Department '{j.DEPARTMENT}' is invalid.");

            if (!j.BASIS.In(lookups.Bases))
                errors.Add(j, $"Basis '{j.BASIS}' is invalid.");

            if (j.AMT.IsBlank() || !j.AMT.IsNumeric())
                errors.Add(j, "Amount is missing or not a valid number.");

            var periodValid = !j.PERIOD.IsBlank() && (j.PERIOD.Right(2) + "/01/" + j.PERIOD.Left(4)).IsDate();
            if (!periodValid)
                errors.Add(j, $"Period '{j.PERIOD}' is invalid (expected YYYYMM).");

            if (!j.ENTRDATE.IsDate())
                errors.Add(j, $"Entry date '{j.ENTRDATE}' is not a valid date.");

            if (j.STATUS is not ("P" or "U"))
                errors.Add(j, $"Status '{j.STATUS}' is invalid. Must be 'P' or 'U'.");

            if (j.REF.IsBlank())
                errors.Add(j, "REF is required.");

            if (entity is not null && periodValid && int.TryParse(j.PERIOD, out var period))
                ValidatePeriodIsOpen(j, period, entity, errors);
        }

        // Every REF must balance to zero.
        foreach (var entry in rows.GroupBy(r => r.REF))
        {
            var total = entry.Where(r => r.AMT.IsNumeric())
                             .Sum(r => Math.Round(decimal.Parse(r.AMT!, CultureInfo.CurrentCulture), 2));
            if (Math.Round(total, 2) != 0)
                errors.Add(new ImportError(0, $"REF '{entry.Key}' is out of balance by {total:C}."));
        }

        return errors;
    }

    /// <summary>The period must be open (not before CURPED, not after MAXPD) and at most 4 months after CURPED.</summary>
    private static void ValidatePeriodIsOpen(JournalRow j, int period, Entity entity, ImportErrors errors)
    {
        var shown = $"{j.PERIOD.Right(2)}/{j.PERIOD.Left(4)}";

        if (int.TryParse(entity.CURPED, out var curPed) && curPed > period)
            errors.Add(j, $"Period {shown} is closed.");

        if (int.TryParse(entity.MAXPD, out var maxPd) && maxPd < period)
            errors.Add(j, $"Period {shown} is after the maximum open period.");

        if (int.TryParse(entity.CURPED, out curPed))
        {
            var cur = curPed.ToString(CultureInfo.InvariantCulture);
            if (DateTime.TryParse(cur.Right(2) + "-01-" + cur.Left(4), out var curDate) &&
                period > int.Parse(curDate.AddMonths(4).ToString("yyyyMM", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture))
            {
                errors.Add(j, "Posting period is more than 4 months from the current period.");
            }
        }
    }

    // ── 4. Save ──────────────────────────────────────────────────────────────

    /// <summary>
    /// One transaction: give each distinct REF the next MRISEQ 'JOURNAL' number, insert every
    /// row into JOURNAL, and move MRISEQ on. Returns the entry count and the first new REF.
    /// </summary>
    private static async Task<(int EntryCount, string FirstRef)> SaveAsync(SqlConnection cn, List<JournalRow> rows, string userId)
    {
        await using var tx = (SqlTransaction)await cn.BeginTransactionAsync();

        var seq = await Database.GetLastUsedSequenceAsync(cn, tx, "JOURNAL");
        var refLength = await Database.GetFieldLengthAsync(cn, tx, "journal", "REF");
        var now = Database.Timestamp();

        var entries = rows.GroupBy(r => r.REF).ToList();
        var firstRef = Database.FormatSequenceId(seq + 1, refLength);

        foreach (var entry in entries)
        {
            var newRef = Database.FormatSequenceId(++seq, refLength);
            foreach (var row in entry)
            {
                row.REF = newRef;
                row.USERID = userId;
                row.LASTDATE = now;
            }
        }

        await cn.ExecuteAsync(Database.InsertSql<JournalRow>("JOURNAL"), rows, tx);
        await Database.SetLastUsedSequenceAsync(cn, tx, "JOURNAL", seq);

        await tx.CommitAsync();
        return (entries.Count, firstRef);
    }
}
