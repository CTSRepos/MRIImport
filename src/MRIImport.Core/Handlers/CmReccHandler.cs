using System.Globalization;
using Microsoft.Extensions.Logging;
using MRIImport.Core.Common;
using MRIImport.Core.Data;
using MRIImport.Core.Files;
using MRIImport.Core.Models;

namespace MRIImport.Core.Handlers;

/// <summary>Reference data for <see cref="CmReccHandler"/>.</summary>
public sealed record CmReccReferenceData(
    IReadOnlyDictionary<string, MRIBuilding> Buildings,
    IReadOnlySet<(string BldgId, string LeasId)> Leases,
    IReadOnlySet<string> IncomeCategories,
    IReadOnlySet<string> Departments,
    IReadOnlySet<string> RealTaxGroups,
    IReadOnlySet<string> SqftTypes);

/// <summary>
/// Recurring charges into the MRI CMRECC table.
/// Validates required fields, foreign keys, EFFDATE on or after the building's BILLDATE,
/// and duplicate keys within the file. Before inserting, ends any active charge for the
/// same building, lease and income category (ENDDATE = EFFDATE - 1). One transaction.
/// </summary>
public sealed class CmReccHandler(ImportFileReader reader, IMriDbFactory dbFactory, ILogger<CmReccHandler> logger)
    : ImportHandlerBase<MRICmRecc, CmReccReferenceData>(reader, dbFactory, logger)
{
    public override string ImportName => "Import Recurring Charges";
    public override string? TemplateFileName => "CMRECC_UPLOAD_TEMPLATE.xlsx";

    public override IReadOnlyList<string> InfoText =>
    [
        "Upload an XLSX or CSV file to import recurring charges into MRI.",
        "The file must contain a worksheet named 'IMPORT' (XLSX) or be a standard CSV.",
        "Required fields: BLDGID, LEASID, INCCAT, EFFDATE, FRQUENCY, MFEXEMPT, CHARGEDAY, ADVANCE, INEFFECT, PROPOSED.",
        "EFFDATE must be on or after the building's current billing date.",
        "If an active recurring charge already exists for the same building, lease, and income category, " +
            "its end date will automatically be set to one day before the new effective date.",
        "All changes are applied in a single transaction — if any row fails, nothing is saved."
    ];

    protected internal override void Normalize(MRICmRecc r)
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

    protected override async Task<CmReccReferenceData> LoadReferenceDataAsync(MriDb db, CancellationToken cancellationToken) =>
        new(
            (await db.GetBuildingListAsync(cancellationToken)).ToKeyDictionary(b => b.BLDGID),
            CmMiscHandler.LeaseKeys(await db.GetLeaseListAsync(cancellationToken)),
            (await db.GetIncomeCategoryListAsync(cancellationToken)).ToKeySet(i => i.INCCAT),
            (await db.GetDepartmentListAsync(cancellationToken)).ToKeySet(d => d.DEPARTMENT),
            (await db.GetRealTaxGroupListAsync(cancellationToken)).ToKeySet(g => g.RTAXGRPID),
            (await db.GetSqftTypeListAsync(cancellationToken)).ToKeySet(s => s.SQFTTYPE));

    private static readonly (Func<MRICmRecc, string?> Get, string Message)[] s_requiredFields =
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

    protected internal override List<ImportError> Validate(IReadOnlyList<MRICmRecc> rows, CmReccReferenceData reference)
    {
        var errors = new List<ImportError>();
        var keysSeen = new HashSet<string>(StringComparer.Ordinal);
        void Add(MRICmRecc r, string message) => errors.Add(new ImportError(r.LineNumber, message));

        foreach (var r in rows)
        {
            foreach (var (get, message) in s_requiredFields)
            {
                if (get(r).IsBlank())
                    Add(r, message);
            }

            DateTime? effDate = null;
            if (!r.EFFDATE.IsBlank())
            {
                if (DateTime.TryParse(r.EFFDATE, out var parsed))
                    effDate = parsed;
                else
                    Add(r, $"Effective date '{r.EFFDATE}' is not a valid date.");
            }

            var building = reference.Buildings.Find(r.BLDGID);
            if (!r.BLDGID.IsBlank() && building is null)
                Add(r, $"Building '{r.BLDGID}' does not exist.");

            if (effDate is { } eff && building?.BILLDATE is { } billDate && eff.Date < billDate.Date)
                Add(r, $"Effective date cannot be before {billDate.ToString("MM/dd/yyyy", CultureInfo.InvariantCulture)} " +
                       $"(building '{r.BLDGID}' billing date).");

            if (!r.BLDGID.IsBlank() && !r.LEASID.IsBlank() && !reference.Leases.Contains((r.BLDGID!, r.LEASID!)))
                Add(r, $"Lease '{r.LEASID}' does not exist for building '{r.BLDGID}'.");

            if (!r.INCCAT.IsBlank() && !reference.IncomeCategories.Has(r.INCCAT))
                Add(r, $"Income category '{r.INCCAT}' does not exist.");

            if (!r.DEPARTMENT.IsBlank() && !reference.Departments.Has(r.DEPARTMENT))
                Add(r, $"Department '{r.DEPARTMENT}' does not exist.");

            if (!r.RTAXGRPID.IsBlank() && !reference.RealTaxGroups.Has(r.RTAXGRPID))
                Add(r, $"Real estate tax group '{r.RTAXGRPID}' does not exist.");

            if (!r.SQFTTYPE.IsBlank() && !reference.SqftTypes.Has(r.SQFTTYPE))
                Add(r, $"Square foot type '{r.SQFTTYPE}' does not exist.");

            if (!r.BLDGID.IsBlank() && !r.LEASID.IsBlank() && !r.INCCAT.IsBlank() && effDate is { } key &&
                !keysSeen.Add($"{r.BLDGID}|{r.LEASID}|{r.INCCAT}|{key:yyyy-MM-dd}"))
                Add(r,
                    $"Duplicate row in file: building '{r.BLDGID}', lease '{r.LEASID}', " +
                    $"income category '{r.INCCAT}', effective date '{r.EFFDATE}' " +
                    "appears more than once. Each combination must be unique.");
        }

        return errors;
    }

    protected override async Task<string> UploadAsync(MriDb db, List<MRICmRecc> rows, ImportContext context)
    {
        var (inserted, ended) = await db.UploadCmReccAsync(rows, context.UserId);
        var endedNote = ended > 0
            ? $" {ended} existing {Plural(ended, "charge was", "charges were")} ended."
            : string.Empty;
        return $"{inserted} recurring {Plural(inserted, "charge", "charges")} imported successfully.{endedNote}";
    }
}
