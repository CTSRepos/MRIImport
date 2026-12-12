using System.Globalization;
using Dapper;
using Microsoft.Data.SqlClient;
using MRIImport.Shared;

namespace MRIImport.Imports.RecurringCharges;

/// <summary>
/// Recurring charges into CMRECC. Before inserting, any active charge for the same building,
/// lease and income category is ended the day before the new effective date.
/// </summary>
public sealed class RecurringChargesImport(Database database)
{
    public async Task<ImportResult> RunAsync(ImportRequest request)
    {
        var rows = SpreadsheetReader.Read<RecurringChargeRow>(request.FilePath);
        foreach (var row in rows)
            Normalize(row);

        await using var cn = await database.OpenAsync(request.Database);

        var errors = Validate(rows, await LoadLookupsAsync(cn));
        if (errors.Count > 0)
            return ImportResult.Invalid(errors);

        var ended = await SaveAsync(cn, rows, request.UserId);
        var endedNote = ended > 0 ? $" {ended} existing {Text.Plural(ended, "charge was", "charges were")} ended." : "";
        return ImportResult.Ok(
            $"{rows.Count} recurring {Text.Plural(rows.Count, "charge", "charges")} imported successfully.{endedNote}");
    }

    // ── 1. Normalise ─────────────────────────────────────────────────────────

    internal static void Normalize(RecurringChargeRow r)
    {
        r.BLDGID = r.BLDGID.TrimUpper();
        r.LEASID = r.LEASID.TrimUpper();
        r.INCCAT = r.INCCAT.TrimUpper();
        r.FRQUENCY = r.FRQUENCY.TrimUpper();
        r.MFEXEMPT = r.MFEXEMPT.TrimUpper();
        r.CHARGEDAY = r.CHARGEDAY.TrimUpper();
        r.ADVANCE = r.ADVANCE.TrimUpper();
        r.INEFFECT = r.INEFFECT.TrimUpper();
        r.PROPOSED = r.PROPOSED.TrimUpper();
        r.DEPARTMENT = r.DEPARTMENT.TrimUpperOrNull();
        r.RTAXGRPID = r.RTAXGRPID.TrimUpperOrNull();
        r.SQFTTYPE = r.SQFTTYPE.TrimUpperOrNull();
    }

    // ── 2. Look-up data ──────────────────────────────────────────────────────

    internal sealed record Lookups(
        IReadOnlyDictionary<string, DateTime?> BuildingBillDates,
        IReadOnlySet<(string BldgId, string LeasId)> Leases,
        IReadOnlySet<string> IncomeCategories,
        IReadOnlySet<string> Departments,
        IReadOnlySet<string> RealTaxGroups,
        IReadOnlySet<string> SqftTypes);

    private static async Task<Lookups> LoadLookupsAsync(SqlConnection cn)
    {
        var buildings = await cn.QueryAsync<(string? BldgId, DateTime? BillDate)>("SELECT RTRIM(BLDGID), BILLDATE FROM BLDG (NOLOCK)");

        return new Lookups(
            buildings.Where(b => b.BldgId is not null).DistinctBy(b => b.BldgId).ToDictionary(b => b.BldgId!, b => b.BillDate),
            (await cn.QueryAsync<(string, string)>("SELECT RTRIM(BLDGID), RTRIM(LEASID) FROM LEAS (NOLOCK)")).ToHashSet(),
            await Database.QueryCodesAsync(cn, "SELECT RTRIM(INCCAT) FROM INCH (NOLOCK)"),
            await Database.QueryCodesAsync(cn, "SELECT RTRIM(DEPARTMENT) FROM GDEP"),
            await Database.QueryCodesAsync(cn, "SELECT RTRIM(RTAXGRPID) FROM RTAXGRP (NOLOCK)"),
            await Database.QueryCodesAsync(cn, "SELECT RTRIM(SQFTTYPE) FROM SQTY (NOLOCK)"));
    }

    // ── 3. Validate ──────────────────────────────────────────────────────────

    private static readonly (Func<RecurringChargeRow, string?> Value, string Message)[] s_required =
    [
        (r => r.BLDGID, "Building ID (BLDGID) is required."),
        (r => r.LEASID, "Lease ID (LEASID) is required."),
        (r => r.INCCAT, "Income category (INCCAT) is required."),
        (r => r.EFFDATE, "Effective date (EFFDATE) is required."),
        (r => r.FRQUENCY, "Frequency (FRQUENCY) is required."),
        (r => r.MFEXEMPT, "Management fee exempt flag (MFEXEMPT) is required."),
        (r => r.CHARGEDAY, "Charge day (CHARGEDAY) is required."),
        (r => r.ADVANCE, "Advance flag (ADVANCE) is required."),
        (r => r.INEFFECT, "In effect flag (INEFFECT) is required."),
        (r => r.PROPOSED, "Proposed flag (PROPOSED) is required."),
    ];

    internal static ImportErrors Validate(IReadOnlyList<RecurringChargeRow> rows, Lookups lookups)
    {
        var errors = new ImportErrors();
        var keysSeen = new HashSet<string>(StringComparer.Ordinal);

        foreach (var r in rows)
        {
            foreach (var (value, message) in s_required)
            {
                if (value(r).IsBlank())
                    errors.Add(r, message);
            }

            DateTime? effDate = null;
            if (!r.EFFDATE.IsBlank())
            {
                if (DateTime.TryParse(r.EFFDATE, out var parsed)) effDate = parsed;
                else errors.Add(r, $"Effective date '{r.EFFDATE}' is not a valid date.");
            }

            var buildingExists = lookups.BuildingBillDates.TryGetValue(r.BLDGID ?? "", out var billDate);
            if (!r.BLDGID.IsBlank() && !buildingExists)
                errors.Add(r, $"Building '{r.BLDGID}' does not exist.");

            if (effDate is { } eff && billDate is { } bill && eff.Date < bill.Date)
                errors.Add(r, $"Effective date cannot be before {bill.ToString("MM/dd/yyyy", CultureInfo.InvariantCulture)} " +
                              $"(building '{r.BLDGID}' billing date).");

            if (!r.BLDGID.IsBlank() && !r.LEASID.IsBlank() && !lookups.Leases.Contains((r.BLDGID!, r.LEASID!)))
                errors.Add(r, $"Lease '{r.LEASID}' does not exist for building '{r.BLDGID}'.");

            if (!r.INCCAT.IsBlank() && !r.INCCAT.In(lookups.IncomeCategories))
                errors.Add(r, $"Income category '{r.INCCAT}' does not exist.");

            if (!r.DEPARTMENT.IsBlank() && !r.DEPARTMENT.In(lookups.Departments))
                errors.Add(r, $"Department '{r.DEPARTMENT}' does not exist.");

            if (!r.RTAXGRPID.IsBlank() && !r.RTAXGRPID.In(lookups.RealTaxGroups))
                errors.Add(r, $"Real estate tax group '{r.RTAXGRPID}' does not exist.");

            if (!r.SQFTTYPE.IsBlank() && !r.SQFTTYPE.In(lookups.SqftTypes))
                errors.Add(r, $"Square foot type '{r.SQFTTYPE}' does not exist.");

            if (!r.BLDGID.IsBlank() && !r.LEASID.IsBlank() && !r.INCCAT.IsBlank() && effDate is { } key &&
                !keysSeen.Add($"{r.BLDGID}|{r.LEASID}|{r.INCCAT}|{key:yyyy-MM-dd}"))
                errors.Add(r,
                    $"Duplicate row in file: building '{r.BLDGID}', lease '{r.LEASID}', " +
                    $"income category '{r.INCCAT}', effective date '{r.EFFDATE}' " +
                    "appears more than once. Each combination must be unique.");
        }

        return errors;
    }

    // ── 4. Save ──────────────────────────────────────────────────────────────

    private const string EndOverlappingSql = """
        UPDATE CMRECC
        SET    ENDDATE  = DATEADD(day, -1, @EFFDATE)
              ,LASTDATE = @LASTDATE
              ,USERID   = @USERID
        WHERE  BLDGID  = @BLDGID
        AND    LEASID  = @LEASID
        AND    INCCAT  = @INCCAT
        AND    EFFDATE <= @EFFDATE
        AND    (ENDDATE IS NULL OR ENDDATE >= @EFFDATE)
        """;

    /// <summary>One transaction: end overlapping active charges, then insert the new rows. Returns how many were ended.</summary>
    private static async Task<int> SaveAsync(SqlConnection cn, List<RecurringChargeRow> rows, string userId)
    {
        var now = Database.Timestamp();
        foreach (var row in rows)
        {
            row.USERID = userId;
            row.LASTDATE = now;
        }

        await using var tx = (SqlTransaction)await cn.BeginTransactionAsync();

        var ended = 0;
        foreach (var row in rows)
            ended += await cn.ExecuteAsync(EndOverlappingSql, new { row.EFFDATE, row.BLDGID, row.LEASID, row.INCCAT, LASTDATE = now, USERID = userId }, tx);

        await cn.ExecuteAsync(Database.InsertSql<RecurringChargeRow>("CMRECC"), rows, tx);

        await tx.CommitAsync();
        return ended;
    }
}
