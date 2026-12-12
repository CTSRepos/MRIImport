using Dapper;
using Microsoft.Data.SqlClient;
using MRIImport.Shared;

namespace MRIImport.Imports.Budget;

/// <summary>
/// Budget rows into BUDGETS. Inserts only, or with <c>updateExisting</c> upserts (MERGE) on the
/// full primary key: ACCTNUM, ENTITYID, DEPARTMENT, BASIS, BUDTYPE, PERIOD.
/// </summary>
public sealed class BudgetImport(Database database)
{
    public async Task<ImportResult> RunAsync(ImportRequest request, bool updateExisting)
    {
        var rows = SpreadsheetReader.Read<BudgetRow>(request.FilePath);
        foreach (var row in rows)
            Normalize(row);

        await using var cn = await database.OpenAsync(request.Database);

        var errors = Validate(rows, await LoadLookupsAsync(cn));
        if (errors.Count > 0)
            return ImportResult.Invalid(errors);

        var (inserted, updated) = await SaveAsync(cn, rows, request.UserId, updateExisting);
        return ImportResult.Ok(updateExisting
            ? $"{inserted} budget {Text.Plural(inserted, "row", "rows")} inserted, {updated} {Text.Plural(updated, "row", "rows")} updated."
            : $"{inserted} budget {Text.Plural(inserted, "row", "rows")} imported successfully.");
    }

    // ── 1. Normalise ─────────────────────────────────────────────────────────

    internal static void Normalize(BudgetRow r)
    {
        r.ENTITYID = r.ENTITYID.TrimUpper();
        r.ACCTNUM = r.ACCTNUM.TrimUpper();
        r.DEPARTMENT = r.DEPARTMENT.TrimUpper();
        r.BASIS = r.BASIS.TrimUpper();
        r.BUDTYPE = r.BUDTYPE.TrimUpper();
        r.PERIOD = (r.PERIOD ?? string.Empty).Trim();
    }

    // ── 2. Look-up data ──────────────────────────────────────────────────────

    internal sealed record Lookups(
        IReadOnlySet<string> Entities,
        IReadOnlySet<string> Accounts,
        IReadOnlySet<string> Departments,
        IReadOnlySet<string> Bases,
        IReadOnlySet<string> BudgetTypes);

    private static async Task<Lookups> LoadLookupsAsync(SqlConnection cn) => new(
        await Database.QueryCodesAsync(cn, "SELECT RTRIM(ENTITYID) FROM ENTITY (NOLOCK)"),
        await Database.QueryCodesAsync(cn, "SELECT UPPER(RTRIM(ACCTNUM)) FROM GACC (NOLOCK) WHERE TYPE IN ('B','C','I') AND ACTIVE = 'Y'"),
        await Database.QueryCodesAsync(cn, "SELECT RTRIM(DEPARTMENT) FROM GDEP"),
        await Database.QueryCodesAsync(cn, "SELECT RTRIM(BASIS) FROM BTYP (NOLOCK)"),
        await Database.QueryCodesAsync(cn, "SELECT RTRIM(BUDTYPE) FROM GBTY (NOLOCK)"));

    // ── 3. Validate ──────────────────────────────────────────────────────────

    internal static ImportErrors Validate(IReadOnlyList<BudgetRow> rows, Lookups lookups)
    {
        var errors = new ImportErrors();
        var keysSeen = new HashSet<string>(StringComparer.Ordinal);

        foreach (var r in rows)
        {
            if (r.PERIOD.IsBlank()) errors.Add(r, "Period (PERIOD) is required.");
            if (r.ENTITYID.IsBlank()) errors.Add(r, "Entity ID (ENTITYID) is required.");
            if (r.DEPARTMENT.IsBlank()) errors.Add(r, "Department (DEPARTMENT) is required.");
            if (r.ACCTNUM.IsBlank()) errors.Add(r, "Account number (ACCTNUM) is required.");
            if (r.BASIS.IsBlank()) errors.Add(r, "Basis (BASIS) is required.");
            if (r.BUDTYPE.IsBlank()) errors.Add(r, "Budget type (BUDTYPE) is required.");

            if (!r.PERIOD.IsBlank() && (r.PERIOD!.Length != 6 || !(r.PERIOD.Right(2) + "/01/" + r.PERIOD.Left(4)).IsDate()))
                errors.Add(r, $"Period '{r.PERIOD}' is not a valid period. Expected format is YYYYMM (e.g. 202401).");

            if (!r.ENTITYID.IsBlank() && !r.ENTITYID.In(lookups.Entities))
                errors.Add(r, $"Entity '{r.ENTITYID}' does not exist.");
            if (!r.ACCTNUM.IsBlank() && !r.ACCTNUM.In(lookups.Accounts))
                errors.Add(r, $"Account number '{r.ACCTNUM}' does not exist or is not active.");
            if (!r.DEPARTMENT.IsBlank() && !r.DEPARTMENT.In(lookups.Departments))
                errors.Add(r, $"Department '{r.DEPARTMENT}' does not exist.");
            if (!r.BASIS.IsBlank() && !r.BASIS.In(lookups.Bases))
                errors.Add(r, $"Basis '{r.BASIS}' does not exist.");
            if (!r.BUDTYPE.IsBlank() && !r.BUDTYPE.In(lookups.BudgetTypes))
                errors.Add(r, $"Budget type '{r.BUDTYPE}' does not exist.");

            string?[] key = [r.ACCTNUM, r.ENTITYID, r.DEPARTMENT, r.BASIS, r.BUDTYPE, r.PERIOD];
            if (key.All(k => !k.IsBlank()) && !keysSeen.Add(string.Join('|', key)))
                errors.Add(r,
                    $"Duplicate row in file: account '{r.ACCTNUM}', entity '{r.ENTITYID}', " +
                    $"department '{r.DEPARTMENT}', basis '{r.BASIS}', " +
                    $"budget type '{r.BUDTYPE}', period '{r.PERIOD}' appears more than once.");
        }

        return errors;
    }

    // ── 4. Save ──────────────────────────────────────────────────────────────

    private const string MergeSql = """
        MERGE BUDGETS AS target
        USING (SELECT @ACCTNUM    ACCTNUM
                     ,@ENTITYID   ENTITYID
                     ,@DEPARTMENT DEPARTMENT
                     ,@BASIS      BASIS
                     ,@BUDTYPE    BUDTYPE
                     ,@PERIOD     PERIOD
                     ,@ACTIVITY   ACTIVITY
                     ,@LASTDATE   LASTDATE
                     ,@USERID     USERID
                     ,@LOCKED     LOCKED) AS src
           ON (    target.ACCTNUM    = src.ACCTNUM
               AND target.ENTITYID   = src.ENTITYID
               AND target.DEPARTMENT = src.DEPARTMENT
               AND target.BASIS      = src.BASIS
               AND target.BUDTYPE    = src.BUDTYPE
               AND target.PERIOD     = src.PERIOD)
        WHEN MATCHED THEN
            UPDATE SET ACTIVITY = src.ACTIVITY
                      ,LASTDATE = src.LASTDATE
                      ,USERID   = src.USERID
                      ,LOCKED   = src.LOCKED
        WHEN NOT MATCHED THEN
            INSERT (PERIOD, ENTITYID, DEPARTMENT, ACCTNUM, BASIS,
                    BUDTYPE, ACTIVITY, LASTDATE, USERID, LOCKED)
            VALUES (src.PERIOD, src.ENTITYID, src.DEPARTMENT, src.ACCTNUM, src.BASIS,
                    src.BUDTYPE, src.ACTIVITY, src.LASTDATE, src.USERID, src.LOCKED)
        OUTPUT $action;
        """;

    /// <summary>One transaction. Insert mode lets the primary key reject rows that already exist.</summary>
    private static async Task<(int Inserted, int Updated)> SaveAsync(
        SqlConnection cn, List<BudgetRow> rows, string userId, bool updateExisting)
    {
        var now = Database.Timestamp();
        foreach (var row in rows)
        {
            row.USERID = userId;
            row.LASTDATE = now;
        }

        await using var tx = (SqlTransaction)await cn.BeginTransactionAsync();
        int inserted = 0, updated = 0;

        if (updateExisting)
        {
            foreach (var row in rows)
            {
                if (await cn.QuerySingleAsync<string>(MergeSql, row, tx) == "INSERT") inserted++;
                else updated++;
            }
        }
        else
        {
            await cn.ExecuteAsync(Database.InsertSql<BudgetRow>("BUDGETS"), rows, tx);
            inserted = rows.Count;
        }

        await tx.CommitAsync();
        return (inserted, updated);
    }
}
