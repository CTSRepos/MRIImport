using Microsoft.Extensions.Logging;
using MRIImport.Core.Common;
using MRIImport.Core.Data;
using MRIImport.Core.Files;
using MRIImport.Core.Models;

namespace MRIImport.Core.Handlers;

/// <summary>Reference data for <see cref="BudgetHandler"/>.</summary>
public sealed record BudgetReferenceData(
    IReadOnlySet<string> Entities,
    IReadOnlySet<string> Accounts,
    IReadOnlySet<string> Departments,
    IReadOnlySet<string> Bases,
    IReadOnlySet<string> BudgetTypes);

/// <summary>
/// Budget rows into the MRI BUDGETS table.
/// Validates required primary-key fields, PERIOD format (YYYYMM), the five foreign keys
/// (ENTITY, GACC, GDEP, BTYP, GBTY), and duplicate keys within the file.
/// Inserts only, or upserts with MERGE when <see cref="UpdateExistingKey"/> is "True".
/// </summary>
public sealed class BudgetHandler(ImportFileReader reader, IMriDbFactory dbFactory, ILogger<BudgetHandler> logger)
    : ImportHandlerBase<MRIBudget, BudgetReferenceData>(reader, dbFactory, logger)
{
    /// <summary>Extra parameter: "True" to update rows that already exist.</summary>
    public const string UpdateExistingKey = "updateExisting";

    public override string ImportName => "Import Budgets";
    public override string? TemplateFileName => "BUDGET_UPLOAD_TEMPLATE.xlsx";

    public override IReadOnlyList<string> InfoText =>
    [
        "Upload an XLSX or CSV file to import budget data into MRI.",
        "The file must contain a worksheet named 'IMPORT' (XLSX) or be a standard CSV.",
        "Required fields: PERIOD, ENTITYID, DEPARTMENT, ACCTNUM, BASIS, BUDTYPE.",
        "PERIOD format: YYYYMM (e.g. 202401 for January 2024).",
        "Check 'Update existing records' to update rows that already exist in the database " +
            "(matched on ACCTNUM + ENTITYID + DEPARTMENT + BASIS + BUDTYPE + PERIOD). " +
            "Without this option, the import will fail if any row already exists.",
        "All rows are saved in a single transaction — if any row fails, nothing is saved."
    ];

    protected internal override void Normalize(MRIBudget r)
    {
        r.ENTITYID = r.ENTITYID.TrimUpper();
        r.ACCTNUM = r.ACCTNUM.TrimUpper();
        r.DEPARTMENT = r.DEPARTMENT.TrimUpper();
        r.BASIS = r.BASIS.TrimUpper();
        r.BUDTYPE = r.BUDTYPE.TrimUpper();
        r.PERIOD = (r.PERIOD ?? string.Empty).Trim();
    }

    protected override async Task<BudgetReferenceData> LoadReferenceDataAsync(MriDb db, CancellationToken cancellationToken) =>
        new(
            (await db.GetEntityListAsync(cancellationToken)).ToKeySet(e => e.ENTITYID),
            (await db.GetAccountListAsync(cancellationToken)).ToKeySet(a => a.ACCTNUM),
            (await db.GetDepartmentListAsync(cancellationToken)).ToKeySet(d => d.DEPARTMENT),
            (await db.GetBasisListAsync(cancellationToken)).ToKeySet(b => b.BASIS),
            (await db.GetBudgetTypeListAsync(cancellationToken)).ToKeySet(b => b.BUDTYPE));

    protected internal override List<ImportError> Validate(IReadOnlyList<MRIBudget> rows, BudgetReferenceData reference)
    {
        var errors = new List<ImportError>();
        var keysSeen = new HashSet<string>(StringComparer.Ordinal);
        void Add(MRIBudget r, string message) => errors.Add(new ImportError(r.LineNumber, message));

        foreach (var r in rows)
        {
            // Required / primary-key fields
            if (r.PERIOD.IsBlank()) Add(r, "Period (PERIOD) is required.");
            if (r.ENTITYID.IsBlank()) Add(r, "Entity ID (ENTITYID) is required.");
            if (r.DEPARTMENT.IsBlank()) Add(r, "Department (DEPARTMENT) is required.");
            if (r.ACCTNUM.IsBlank()) Add(r, "Account number (ACCTNUM) is required.");
            if (r.BASIS.IsBlank()) Add(r, "Basis (BASIS) is required.");
            if (r.BUDTYPE.IsBlank()) Add(r, "Budget type (BUDTYPE) is required.");

            if (!r.PERIOD.IsBlank())
            {
                var periodDate = r.PERIOD.Right(2) + "/01/" + r.PERIOD.Left(4);
                if (r.PERIOD!.Length != 6 || !periodDate.IsDate())
                    Add(r, $"Period '{r.PERIOD}' is not a valid period. Expected format is YYYYMM (e.g. 202401).");
            }

            // Foreign keys
            if (!r.ENTITYID.IsBlank() && !reference.Entities.Has(r.ENTITYID))
                Add(r, $"Entity '{r.ENTITYID}' does not exist.");
            if (!r.ACCTNUM.IsBlank() && !reference.Accounts.Has(r.ACCTNUM))
                Add(r, $"Account number '{r.ACCTNUM}' does not exist or is not active.");
            if (!r.DEPARTMENT.IsBlank() && !reference.Departments.Has(r.DEPARTMENT))
                Add(r, $"Department '{r.DEPARTMENT}' does not exist.");
            if (!r.BASIS.IsBlank() && !reference.Bases.Has(r.BASIS))
                Add(r, $"Basis '{r.BASIS}' does not exist.");
            if (!r.BUDTYPE.IsBlank() && !reference.BudgetTypes.Has(r.BUDTYPE))
                Add(r, $"Budget type '{r.BUDTYPE}' does not exist.");

            // Duplicate primary key within the file
            string?[] key = [r.ACCTNUM, r.ENTITYID, r.DEPARTMENT, r.BASIS, r.BUDTYPE, r.PERIOD];
            if (key.All(k => !k.IsBlank()) && !keysSeen.Add(string.Join('|', key)))
                Add(r,
                    $"Duplicate row in file: account '{r.ACCTNUM}', entity '{r.ENTITYID}', " +
                    $"department '{r.DEPARTMENT}', basis '{r.BASIS}', " +
                    $"budget type '{r.BUDTYPE}', period '{r.PERIOD}' appears more than once.");
        }

        return errors;
    }

    protected override async Task<string> UploadAsync(MriDb db, List<MRIBudget> rows, ImportContext context)
    {
        var updateExisting = bool.TryParse(context.GetParameter(UpdateExistingKey), out var b) && b;
        var (inserted, updated) = await db.UploadBudgetAsync(rows, context.UserId, updateExisting);

        return updateExisting
            ? $"{inserted} budget {Plural(inserted, "row", "rows")} inserted, {updated} {Plural(updated, "row", "rows")} updated."
            : $"{inserted} budget {Plural(inserted, "row", "rows")} imported successfully.";
    }
}
