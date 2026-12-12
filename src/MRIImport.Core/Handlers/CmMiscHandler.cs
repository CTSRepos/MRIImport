using Microsoft.Extensions.Logging;
using MRIImport.Core.Common;
using MRIImport.Core.Data;
using MRIImport.Core.Files;
using MRIImport.Core.Models;

namespace MRIImport.Core.Handlers;

/// <summary>Reference data for <see cref="CmMiscHandler"/>.</summary>
public sealed record CmMiscReferenceData(
    IReadOnlySet<string> Buildings,
    IReadOnlySet<(string BldgId, string LeasId)> Leases,
    IReadOnlySet<string> IncomeCategories);

/// <summary>
/// Miscellaneous tenant charges into MRI CMMISC, under a new unposted CMBTCH batch whose
/// date and description come from the page (<see cref="BatchDateKey"/>, <see cref="BatchDescriptionKey"/>).
/// </summary>
public sealed class CmMiscHandler(ImportFileReader reader, IMriDbFactory dbFactory, ILogger<CmMiscHandler> logger)
    : ImportHandlerBase<MRICMMisc, CmMiscReferenceData>(reader, dbFactory, logger)
{
    /// <summary>Extra parameter: batch date, yyyy-MM-dd.</summary>
    public const string BatchDateKey = "batchDate";

    /// <summary>Extra parameter: batch description.</summary>
    public const string BatchDescriptionKey = "batchDescription";

    public override string ImportName => "Import Tenant Charges";
    public override string? TemplateFileName => "CMMISC_UPLOAD_TEMPLATE.xlsx";

    public override IReadOnlyList<string> InfoText =>
    [
        "Upload an XLSX or CSV file to import miscellaneous tenant charges into MRI.",
        "The file must contain a worksheet named 'IMPORT' (XLSX) or be a standard CSV.",
        "Required fields: ITEM, BLDGID, LEASID, TRANDATE, INCCAT, SRCCODE, DESCRPTN, TRANAMT.",
        "A batch header record will be created automatically using the batch date and description you provide.",
        "All rows are imported as a single unposted batch."
    ];

    protected override string? CheckParameters(ImportContext context)
    {
        if (context.GetParameter(BatchDateKey).IsBlank())
            return "A batch date is required for tenant charge imports.";
        if (context.GetParameter(BatchDescriptionKey).IsBlank())
            return "A batch description is required for tenant charge imports.";
        return null;
    }

    protected internal override void Normalize(MRICMMisc r)
    {
        r.BLDGID = (r.BLDGID ?? string.Empty).ToUpperInvariant();
        r.LEASID = (r.LEASID ?? string.Empty).ToUpperInvariant();
        r.INCCAT = (r.INCCAT ?? string.Empty).ToUpperInvariant();
    }

    protected override async Task<CmMiscReferenceData> LoadReferenceDataAsync(MriDb db, CancellationToken cancellationToken) =>
        new(
            (await db.GetBuildingListAsync(cancellationToken)).ToKeySet(b => b.BLDGID),
            LeaseKeys(await db.GetLeaseListAsync(cancellationToken)),
            (await db.GetIncomeCategoryListAsync(cancellationToken)).ToKeySet(i => i.INCCAT));

    internal static HashSet<(string, string)> LeaseKeys(IEnumerable<MRILease> leases) =>
        leases.Where(l => l.BLDGID is not null && l.LEASID is not null)
              .Select(l => (l.BLDGID!, l.LEASID!))
              .ToHashSet();

    protected internal override List<ImportError> Validate(IReadOnlyList<MRICMMisc> rows, CmMiscReferenceData reference)
    {
        var errors = new List<ImportError>();
        void Add(MRICMMisc r, string message) => errors.Add(new ImportError(r.LineNumber, message));

        foreach (var r in rows)
        {
            if (r.BLDGID.IsBlank() || !reference.Buildings.Has(r.BLDGID))
                Add(r, $"Building '{r.BLDGID}' is invalid.");

            if (r.LEASID.IsBlank() || !reference.Leases.Contains((r.BLDGID ?? "", r.LEASID!)))
                Add(r, $"Lease '{r.LEASID}' is invalid for building '{r.BLDGID}'.");

            if (r.INCCAT.IsBlank() || !reference.IncomeCategories.Has(r.INCCAT))
                Add(r, $"Income category '{r.INCCAT}' is invalid.");

            if (r.TRANAMT.IsBlank() || !r.TRANAMT.IsNumeric())
                Add(r, "Transaction amount is missing or not a valid number.");

            if (!r.TRANDATE.IsDate())
                Add(r, $"Transaction date '{r.TRANDATE}' is not a valid date.");

            if (r.ITEM.IsBlank())
                Add(r, "ITEM is required.");
        }

        return errors;
    }

    protected override async Task<string> UploadAsync(MriDb db, List<MRICMMisc> rows, ImportContext context)
    {
        var batchId = await db.UploadCmMiscAsync(
            rows, context.GetParameter(BatchDateKey)!, context.GetParameter(BatchDescriptionKey)!);
        return $"{rows.Count} tenant charge rows imported into unposted batch {batchId}.";
    }
}
