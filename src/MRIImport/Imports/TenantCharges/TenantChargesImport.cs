using Dapper;
using Microsoft.Data.SqlClient;
using MRIImport.Shared;

namespace MRIImport.Imports.TenantCharges;

/// <summary>
/// Miscellaneous tenant charges: creates one unposted batch header in CMBTCH (numbered from
/// MRISEQ 'CMBATCH') and inserts every row into CMMISC under it.
/// </summary>
public sealed class TenantChargesImport(Database database)
{
    public async Task<ImportResult> RunAsync(ImportRequest request, DateTime batchDate, string batchDescription)
    {
        var rows = SpreadsheetReader.Read<TenantChargeRow>(request.FilePath);
        foreach (var row in rows)
            Normalize(row);

        await using var cn = await database.OpenAsync(request.Database);

        var errors = Validate(rows, await LoadLookupsAsync(cn));
        if (errors.Count > 0)
            return ImportResult.Invalid(errors);

        var batchId = await SaveAsync(cn, rows, batchDate, batchDescription);
        return ImportResult.Ok($"{rows.Count} tenant charge rows imported into unposted batch {batchId}.");
    }

    // ── 1. Normalise ─────────────────────────────────────────────────────────

    internal static void Normalize(TenantChargeRow r)
    {
        r.BLDGID = (r.BLDGID ?? string.Empty).ToUpperInvariant();
        r.LEASID = (r.LEASID ?? string.Empty).ToUpperInvariant();
        r.INCCAT = (r.INCCAT ?? string.Empty).ToUpperInvariant();
    }

    // ── 2. Look-up data ──────────────────────────────────────────────────────

    internal sealed record Lookups(
        IReadOnlySet<string> Buildings,
        IReadOnlySet<(string BldgId, string LeasId)> Leases,
        IReadOnlySet<string> IncomeCategories);

    private static async Task<Lookups> LoadLookupsAsync(SqlConnection cn) => new(
        await Database.QueryCodesAsync(cn, "SELECT RTRIM(BLDGID) FROM BLDG (NOLOCK)"),
        (await cn.QueryAsync<(string, string)>("SELECT RTRIM(BLDGID), RTRIM(LEASID) FROM LEAS (NOLOCK)")).ToHashSet(),
        await Database.QueryCodesAsync(cn, "SELECT RTRIM(INCCAT) FROM INCH (NOLOCK)"));

    // ── 3. Validate ──────────────────────────────────────────────────────────

    internal static ImportErrors Validate(IReadOnlyList<TenantChargeRow> rows, Lookups lookups)
    {
        var errors = new ImportErrors();

        foreach (var r in rows)
        {
            if (r.BLDGID.IsBlank() || !r.BLDGID.In(lookups.Buildings))
                errors.Add(r, $"Building '{r.BLDGID}' is invalid.");

            if (r.LEASID.IsBlank() || !lookups.Leases.Contains((r.BLDGID ?? "", r.LEASID!)))
                errors.Add(r, $"Lease '{r.LEASID}' is invalid for building '{r.BLDGID}'.");

            if (r.INCCAT.IsBlank() || !r.INCCAT.In(lookups.IncomeCategories))
                errors.Add(r, $"Income category '{r.INCCAT}' is invalid.");

            if (r.TRANAMT.IsBlank() || !r.TRANAMT.IsNumeric())
                errors.Add(r, "Transaction amount is missing or not a valid number.");

            if (!r.TRANDATE.IsDate())
                errors.Add(r, $"Transaction date '{r.TRANDATE}' is not a valid date.");

            if (r.ITEM.IsBlank())
                errors.Add(r, "ITEM is required.");
        }

        return errors;
    }

    // ── 4. Save ──────────────────────────────────────────────────────────────

    /// <summary>One transaction: CMBTCH header, MRISEQ 'CMBATCH', then the CMMISC rows. Returns the batch ID.</summary>
    private static async Task<string> SaveAsync(SqlConnection cn, List<TenantChargeRow> rows, DateTime batchDate, string description)
    {
        await using var tx = (SqlTransaction)await cn.BeginTransactionAsync();

        var seq = await Database.GetLastUsedSequenceAsync(cn, tx, "CMBATCH") + 1;
        var batchId = Database.FormatSequenceId(seq, await Database.GetFieldLengthAsync(cn, tx, "CMBTCH", "CMBATCHID"));

        await cn.ExecuteAsync("""
            INSERT INTO CMBTCH (CMBATCHID, TYPE, STATUS, BATCHDATE, DESCRPTN, CONTENT, INPROGRESS, JOBCOST)
            VALUES (@BatchId, 'N', 'O', @BatchDate, @Description, 'N', 'N', 'N')
            """,
            new { BatchId = batchId, BatchDate = batchDate.Date, Description = description }, tx);

        await Database.SetLastUsedSequenceAsync(cn, tx, "CMBATCH", seq);

        await cn.ExecuteAsync("""
            INSERT INTO CMMISC
                (CMBATCHID, ITEM, BLDGID, LEASID, TRANDATE, INCCAT,
                 SRCCODE,   DESCRPTN, TRANAMT, DEPARTMENT, POSTORDER)
            VALUES
                (@CMBATCHID, @ITEM, @BLDGID, @LEASID, @TRANDATE, @INCCAT,
                 @SRCCODE,  @DESCRPTN, @TRANAMT, '@', @ITEM)
            """,
            rows.Select(r => new { CMBATCHID = batchId, r.ITEM, r.BLDGID, r.LEASID, r.TRANDATE, r.INCCAT, r.SRCCODE, r.DESCRPTN, r.TRANAMT }),
            tx);

        await tx.CommitAsync();
        return batchId;
    }
}
