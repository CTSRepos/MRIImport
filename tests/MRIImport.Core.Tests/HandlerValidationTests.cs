using Microsoft.Extensions.Logging.Abstractions;
using MRIImport.Core.Common;
using MRIImport.Core.Handlers;
using MRIImport.Core.Models;
using static MRIImport.Core.Tests.TestSupport;

namespace MRIImport.Core.Tests;

public class JournalValidationTests
{
    private readonly JournalHandler _handler = new(Reader, DbFactory, NullLogger<JournalHandler>.Instance);

    private static readonly JournalReferenceData s_reference = new(
        Entities: new Dictionary<string, MRIEntity>
        {
            ["00001"] = new() { ENTITYID = "00001", CURPED = "202403", MAXPD = "202406" },
        },
        Accounts: new Dictionary<string, MRIGLAccount>
        {
            ["1000"] = new() { ACCTNUM = "1000", JCREQ = "N" },
            ["2000"] = new() { ACCTNUM = "2000", JCREQ = "N" },
            ["5000"] = new() { ACCTNUM = "5000", JCREQ = "Y" },
        },
        Departments: new HashSet<string> { "@" },
        Jobs: new HashSet<string> { "JOB1" },
        Bases: new HashSet<string> { "A" });

    private static MRIJournal Row(int line, string amt, string acct = "1000", string reference = "R1",
                                  string period = "202404", string entity = "1", string? job = null) => new()
    {
        LineNumber = line, PERIOD = period, REF = reference, SOURCE = "gj", ENTITYID = entity, ACCTNUM = acct,
        DEPARTMENT = "@", BASIS = "a", AMT = amt, ENTRDATE = "04/15/2024", STATUS = "P", JOBCODE = job,
    };

    private List<ImportError> Validate(params MRIJournal[] rows)
    {
        foreach (var r in rows) _handler.Normalize(r);
        return _handler.Validate(rows, s_reference);
    }

    [Fact]
    public void Balanced_entry_is_valid_after_normalisation()
    {
        Assert.Empty(Validate(Row(2, "100.00"), Row(3, "-100.00", acct: "2000")));
    }

    [Fact]
    public void Normalize_pads_entity_and_uppercases_codes()
    {
        var row = Row(2, "1", entity: "7", job: "job1");
        _handler.Normalize(row);
        Assert.Equal(("00007", "A", "GJ", "JOB1"), (row.ENTITYID, row.BASIS, row.SOURCE, row.JOBCODE));
    }

    [Fact]
    public void Unbalanced_ref_is_reported_against_the_file()
    {
        var errors = Validate(Row(2, "100"), Row(3, "-90", acct: "2000"));

        var error = Assert.Single(errors);
        Assert.Equal(0, error.LineNumber);
        Assert.Equal("REF 'R1' is out of balance by $10.00.", error.Message);
    }

    [Fact]
    public void Account_requiring_a_job_code_needs_one()
    {
        var errors = Validate(Row(2, "100", acct: "5000"), Row(3, "-100", acct: "5000", job: "JOB1"));

        Assert.Equal([new ImportError(2, "A job code is required for account '5000'.")], errors);
    }

    [Theory]
    [InlineData("202402", "Period 02/2024 is closed.")]
    [InlineData("202407", "Period 07/2024 is after the maximum open period.")]
    [InlineData("2024AB", "Period '2024AB' is invalid (expected YYYYMM).")]
    public void Period_is_checked_against_the_entity(string period, string expected)
    {
        var errors = Validate(Row(2, "100", period: period), Row(3, "-100", acct: "2000", period: "202404"));
        Assert.Contains(new ImportError(2, expected), errors);
    }

    [Fact]
    public void Unknown_codes_are_all_reported()
    {
        var row = Row(2, "abc", acct: "9999", entity: "9", job: "nope");
        row.DEPARTMENT = "X";
        row.STATUS = "Z";

        var messages = Validate(row).Where(e => e.LineNumber == 2).Select(e => e.Message).ToList();

        Assert.Contains("Account number '9999' is invalid or inactive.", messages);
        Assert.Contains("Entity '00009' is invalid.", messages);
        Assert.Contains("Job code 'NOPE' is invalid or inactive.", messages);
        Assert.Contains("Department 'X' is invalid.", messages);
        Assert.Contains("Amount is missing or not a valid number.", messages);
        Assert.Contains("Status 'Z' is invalid. Must be 'P' or 'U'.", messages);
    }
}

public class BudgetValidationTests
{
    private readonly BudgetHandler _handler = new(Reader, DbFactory, NullLogger<BudgetHandler>.Instance);

    private static readonly BudgetReferenceData s_reference = new(
        Entities: new HashSet<string> { "00001" },
        Accounts: new HashSet<string> { "4000" },
        Departments: new HashSet<string> { "@" },
        Bases: new HashSet<string> { "A" },
        BudgetTypes: new HashSet<string> { "OP" });

    private static MRIBudget Row(int line, string period = "202401") => new()
    {
        LineNumber = line, PERIOD = period, ENTITYID = " 00001 ", ACCTNUM = "4000",
        DEPARTMENT = "@", BASIS = "a", BUDTYPE = "op", ACTIVITY = "10",
    };

    private List<ImportError> Validate(params MRIBudget[] rows)
    {
        foreach (var r in rows) _handler.Normalize(r);
        return _handler.Validate(rows, s_reference);
    }

    [Fact]
    public void Valid_rows_pass() => Assert.Empty(Validate(Row(2), Row(3, "202402")));

    [Fact]
    public void Duplicate_primary_key_in_file_is_reported_on_the_second_row()
    {
        var error = Assert.Single(Validate(Row(2), Row(3)));
        Assert.Equal(3, error.LineNumber);
        Assert.StartsWith("Duplicate row in file", error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("20241")]
    [InlineData("202413")]
    public void Bad_period_is_reported(string period)
    {
        var error = Assert.Single(Validate(Row(2, period)));
        Assert.Contains("is not a valid period", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Missing_fields_are_reported_without_foreign_key_noise()
    {
        var row = new MRIBudget { LineNumber = 5 };
        var messages = Validate(row).Select(e => e.Message).ToList();

        Assert.Equal(6, messages.Count);
        Assert.All(messages, m => Assert.EndsWith("is required.", m, StringComparison.Ordinal));
    }
}

public class CmMiscValidationTests
{
    private readonly CmMiscHandler _handler = new(Reader, DbFactory, NullLogger<CmMiscHandler>.Instance);

    private static readonly CmMiscReferenceData s_reference = new(
        Buildings: new HashSet<string> { "B1" },
        Leases: new HashSet<(string, string)> { ("B1", "L1") },
        IncomeCategories: new HashSet<string> { "RNT" });

    [Fact]
    public void Valid_row_passes_and_lease_must_belong_to_building()
    {
        var good = new MRICMMisc { LineNumber = 2, ITEM = "1", BLDGID = "b1", LEASID = "l1", INCCAT = "rnt", TRANAMT = "5", TRANDATE = "1/1/2024" };
        var wrongLease = new MRICMMisc { LineNumber = 3, ITEM = "2", BLDGID = "b1", LEASID = "l2", INCCAT = "rnt", TRANAMT = "5", TRANDATE = "1/1/2024" };
        foreach (var r in new[] { good, wrongLease }) _handler.Normalize(r);

        var errors = _handler.Validate([good, wrongLease], s_reference);

        Assert.Equal([new ImportError(3, "Lease 'L2' is invalid for building 'B1'.")], errors);
    }

    [Fact]
    public async Task Missing_batch_parameters_fail_before_the_file_is_read()
    {
        var context = new ImportContext
        {
            FilePath = "does-not-exist.csv", OriginalFileName = "x.csv", UserId = "u", ConnectionString = "unused",
            ExtraParameters = new Dictionary<string, string> { [CmMiscHandler.BatchDateKey] = "2024-01-01" },
        };

        var result = await _handler.ExecuteAsync(context, TestContext.Current.CancellationToken);

        Assert.False(result.Success);
        Assert.Equal("A batch description is required for tenant charge imports.", result.Message);
    }
}

public class CmReccValidationTests
{
    private readonly CmReccHandler _handler = new(Reader, DbFactory, NullLogger<CmReccHandler>.Instance);

    private static readonly CmReccReferenceData s_reference = new(
        Buildings: new Dictionary<string, MRIBuilding> { ["B1"] = new() { BLDGID = "B1", BILLDATE = new DateTime(2024, 3, 1) } },
        Leases: new HashSet<(string, string)> { ("B1", "L1") },
        IncomeCategories: new HashSet<string> { "RNT" },
        Departments: new HashSet<string> { "@" },
        RealTaxGroups: new HashSet<string>(),
        SqftTypes: new HashSet<string>());

    private static MRICmRecc Row(int line, string effDate) => new()
    {
        LineNumber = line, BLDGID = "b1", LEASID = "l1", INCCAT = "rnt", EFFDATE = effDate,
        FRQUENCY = "m", MFEXEMPT = "n", CHARGEDAY = "1", ADVANCE = "y", INEFFECT = "y", PROPOSED = "n",
        RTAXGRPID = "  ",
    };

    private List<ImportError> Validate(params MRICmRecc[] rows)
    {
        foreach (var r in rows) _handler.Normalize(r);
        return _handler.Validate(rows, s_reference);
    }

    [Fact]
    public void Valid_row_passes_and_blank_optional_codes_become_null()
    {
        var row = Row(2, "3/1/2024");
        Assert.Empty(Validate(row));
        Assert.Null(row.RTAXGRPID);
    }

    [Fact]
    public void Effective_date_before_building_bill_date_is_rejected()
    {
        var error = Assert.Single(Validate(Row(2, "2/29/2024")));
        Assert.Equal("Effective date cannot be before 03/01/2024 (building 'B1' billing date).", error.Message);
    }

    [Fact]
    public void Same_key_with_differently_formatted_dates_is_a_duplicate()
    {
        var error = Assert.Single(Validate(Row(2, "4/1/2024"), Row(3, "2024-04-01")));
        Assert.Equal(3, error.LineNumber);
    }

    [Fact]
    public void Unknown_optional_codes_are_reported()
    {
        var row = Row(2, "4/1/2024");
        row.SQFTTYPE = "gla";
        Assert.Equal([new ImportError(2, "Square foot type 'GLA' does not exist.")], Validate(row));
    }
}
