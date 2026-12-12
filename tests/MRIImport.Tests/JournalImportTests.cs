using MRIImport.Imports.Journal;
using MRIImport.Shared;

namespace MRIImport.Tests;

public class JournalImportTests
{
    private static readonly JournalImport.Lookups s_lookups = new(
        Entities: new Dictionary<string, JournalImport.Entity>
        {
            ["00001"] = new() { ENTITYID = "00001", CURPED = "202403", MAXPD = "202406" },
        },
        Accounts: new Dictionary<string, JournalImport.Account>
        {
            ["1000"] = new() { ACCTNUM = "1000", JCREQ = "N" },
            ["2000"] = new() { ACCTNUM = "2000", JCREQ = "N" },
            ["5000"] = new() { ACCTNUM = "5000", JCREQ = "Y" },
        },
        Departments: new HashSet<string> { "@" },
        Jobs: new HashSet<string> { "JOB1" },
        Bases: new HashSet<string> { "A" });

    private static JournalRow Row(int line, string amt, string acct = "1000", string reference = "R1",
                                  string period = "202404", string entity = "1", string? job = null) => new()
    {
        LineNumber = line, PERIOD = period, REF = reference, SOURCE = "gj", ENTITYID = entity, ACCTNUM = acct,
        DEPARTMENT = "@", BASIS = "a", AMT = amt, ENTRDATE = "04/15/2024", STATUS = "P", JOBCODE = job,
    };

    private static ImportErrors Validate(params JournalRow[] rows)
    {
        foreach (var r in rows) JournalImport.Normalize(r);
        return JournalImport.Validate(rows, s_lookups);
    }

    [Fact]
    public void Balanced_entry_is_valid_after_normalisation() =>
        Assert.Empty(Validate(Row(2, "100.00"), Row(3, "-100.00", acct: "2000")));

    [Fact]
    public void Normalize_pads_entity_and_uppercases_codes()
    {
        var row = Row(2, "1", entity: "7", job: "job1");
        JournalImport.Normalize(row);
        Assert.Equal(("00007", "A", "GJ", "JOB1"), (row.ENTITYID, row.BASIS, row.SOURCE, row.JOBCODE));
    }

    [Fact]
    public void Unbalanced_ref_is_reported_against_the_file()
    {
        var error = Assert.Single(Validate(Row(2, "100"), Row(3, "-90", acct: "2000")));
        Assert.Equal(new ImportError(0, "REF 'R1' is out of balance by $10.00."), error);
    }

    [Fact]
    public void Account_requiring_a_job_code_needs_one() =>
        Assert.Equal(
            [new ImportError(2, "A job code is required for account '5000'.")],
            Validate(Row(2, "100", acct: "5000"), Row(3, "-100", acct: "5000", job: "JOB1")));

    [Theory]
    [InlineData("202402", "Period 02/2024 is closed.")]
    [InlineData("202407", "Period 07/2024 is after the maximum open period.")]
    [InlineData("2024AB", "Period '2024AB' is invalid (expected YYYYMM).")]
    public void Period_is_checked_against_the_entity(string period, string expected) =>
        Assert.Contains(new ImportError(2, expected),
            Validate(Row(2, "100", period: period), Row(3, "-100", acct: "2000", period: "202404")));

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
