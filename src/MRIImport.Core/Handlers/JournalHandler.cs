using System.Globalization;
using Microsoft.Extensions.Logging;
using MRIImport.Core.Common;
using MRIImport.Core.Data;
using MRIImport.Core.Files;
using MRIImport.Core.Models;

namespace MRIImport.Core.Handlers;

/// <summary>Reference data for <see cref="JournalHandler"/>.</summary>
public sealed record JournalReferenceData(
    IReadOnlyDictionary<string, MRIEntity> Entities,
    IReadOnlyDictionary<string, MRIGLAccount> Accounts,
    IReadOnlySet<string> Departments,
    IReadOnlySet<string> Jobs,
    IReadOnlySet<string> Bases);

/// <summary>
/// GL journal entries into the MRI JOURNAL table.
/// Validates entity, GL account, department, job code, basis, period (open, not past the
/// maximum, at most 4 months ahead), entry date, amount, status, REF, and that every REF balances.
/// New REF numbers are assigned from MRISEQ.
/// </summary>
public sealed class JournalHandler(ImportFileReader reader, IMriDbFactory dbFactory, ILogger<JournalHandler> logger)
    : ImportHandlerBase<MRIJournal, JournalReferenceData>(reader, dbFactory, logger)
{
    public override string ImportName => "Import Journal Entries";
    public override string? TemplateFileName => "JOURNAL_UPLOAD_TEMPLATE.xlsx";

    public override IReadOnlyList<string> InfoText =>
    [
        "Upload an XLSX or CSV file to import General Ledger journal entries into MRI.",
        "The file must contain a worksheet named 'IMPORT' (XLSX) or be a standard CSV.",
        "The first row must be a header row with column names matching the JOURNAL table fields.",
        "Required fields: PERIOD, ENTITYID, ACCTNUM, DEPARTMENT, BASIS, AMT, ENTRDATE, STATUS, REF, SOURCE.",
        "PERIOD format: YYYYMM (e.g. 202401 for January 2024).",
        "STATUS must be 'P' (posted) or 'U' (unposted).",
        "All entries with the same REF must balance to zero (debits = credits).",
        "The import will be rejected if any validation error is found."
    ];

    protected internal override void Normalize(MRIJournal r)
    {
        r.ENTITYID = (r.ENTITYID ?? string.Empty).PadLeft(5, '0').ToUpperInvariant();
        r.ACCTNUM = (r.ACCTNUM ?? string.Empty).ToUpperInvariant();
        r.JOBCODE = r.JOBCODE.IsBlank() ? r.JOBCODE : r.JOBCODE!.ToUpperInvariant();
        r.BASIS = (r.BASIS ?? string.Empty).ToUpperInvariant();
        r.SOURCE = (r.SOURCE ?? string.Empty).ToUpperInvariant();
        r.REF = (r.REF ?? string.Empty).ToUpperInvariant();
    }

    protected override async Task<JournalReferenceData> LoadReferenceDataAsync(MriDb db, CancellationToken cancellationToken) =>
        new(
            (await db.GetEntityListAsync(cancellationToken)).ToKeyDictionary(e => e.ENTITYID),
            (await db.GetAccountListAsync(cancellationToken)).ToKeyDictionary(a => a.ACCTNUM),
            (await db.GetDepartmentListAsync(cancellationToken)).ToKeySet(d => d.DEPARTMENT),
            (await db.GetJobListAsync(cancellationToken)).ToKeySet(j => j.JOBCODE),
            (await db.GetBasisListAsync(cancellationToken)).ToKeySet(b => b.BASIS));

    protected internal override List<ImportError> Validate(IReadOnlyList<MRIJournal> rows, JournalReferenceData reference)
    {
        var errors = new List<ImportError>();
        void Add(MRIJournal j, string message) => errors.Add(new ImportError(j.LineNumber, message));

        foreach (var j in rows)
        {
            var account = reference.Accounts.Find(j.ACCTNUM);
            if (account is null)
                Add(j, $"Account number '{j.ACCTNUM}' is invalid or inactive.");

            if (account?.JCREQ == "Y" && j.JOBCODE.IsBlank())
                Add(j, $"A job code is required for account '{j.ACCTNUM}'.");

            var entity = reference.Entities.Find(j.ENTITYID);
            if (entity is null)
                Add(j, $"Entity '{j.ENTITYID}' is invalid.");

            if (!j.JOBCODE.IsBlank() && !reference.Jobs.Has(j.JOBCODE))
                Add(j, $"Job code '{j.JOBCODE}' is invalid or inactive.");

            if (!reference.Departments.Has(j.DEPARTMENT))
                Add(j, $"Department '{j.DEPARTMENT}' is invalid.");

            if (!reference.Bases.Has(j.BASIS))
                Add(j, $"Basis '{j.BASIS}' is invalid.");

            if (j.AMT.IsBlank() || !j.AMT.IsNumeric())
                Add(j, "Amount is missing or not a valid number.");

            var periodDate = j.PERIOD.Right(2) + "/01/" + j.PERIOD.Left(4);
            var periodValid = !j.PERIOD.IsBlank() && periodDate.IsDate();
            if (!periodValid)
                Add(j, $"Period '{j.PERIOD}' is invalid (expected YYYYMM).");

            if (!j.ENTRDATE.IsDate())
                Add(j, $"Entry date '{j.ENTRDATE}' is not a valid date.");

            if (j.STATUS is not ("P" or "U"))
                Add(j, $"Status '{j.STATUS}' is invalid. Must be 'P' or 'U'.");

            if (j.REF.IsBlank())
                Add(j, "REF is required.");

            if (entity is not null && periodValid)
                ValidatePeriodAgainstEntity(j, entity, Add);
        }

        // Every REF must balance to zero.
        foreach (var refGroup in rows.GroupBy(r => r.REF))
        {
            var total = refGroup
                .Where(r => r.AMT.IsNumeric())
                .Sum(r => Math.Round(decimal.Parse(r.AMT!, CultureInfo.CurrentCulture), 2));

            if (Math.Round(total, 2) != 0)
                errors.Add(new ImportError(0, $"REF '{refGroup.Key}' is out of balance by {total:C}."));
        }

        return errors;
    }

    /// <summary>Period must be open (not before CURPED), within MAXPD, and at most 4 months after CURPED.</summary>
    private static void ValidatePeriodAgainstEntity(MRIJournal j, MRIEntity entity, Action<MRIJournal, string> add)
    {
        if (!int.TryParse(j.PERIOD, out var period))
            return;

        var periodText = $"{j.PERIOD.Right(2)}/{j.PERIOD.Left(4)}";

        if (int.TryParse(entity.CURPED, out var curPed) && curPed > period)
            add(j, $"Period {periodText} is closed.");

        if (int.TryParse(entity.MAXPD, out var maxPd) && maxPd < period)
            add(j, $"Period {periodText} is after the maximum open period.");

        if (int.TryParse(entity.CURPED, out curPed))
        {
            var curPedStr = curPed.ToString(CultureInfo.InvariantCulture);
            if (DateTime.TryParse(curPedStr.Right(2) + "-01-" + curPedStr.Left(4), out var curDate))
            {
                var maxAllowed = int.Parse(curDate.AddMonths(4).ToString("yyyyMM", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);
                if (period > maxAllowed)
                    add(j, "Posting period is more than 4 months from the current period.");
            }
        }
    }

    protected override async Task<string> UploadAsync(MriDb db, List<MRIJournal> rows, ImportContext context)
    {
        var (rowCount, entryCount, firstRef) = await db.UploadJournalAsync(rows, context.UserId, keepGlRefs: false);
        return $"{rowCount} rows imported into {entryCount} journal {Plural(entryCount, "entry", "entries")}. " +
               $"The {Plural(entryCount, "", "first ")}reference number is {firstRef}.";
    }
}
