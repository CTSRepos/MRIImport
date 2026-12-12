using MRIImport.Imports.Budget;
using MRIImport.Shared;

namespace MRIImport.Tests;

public class BudgetImportTests
{
    private static readonly BudgetImport.Lookups s_lookups = new(
        Entities: new HashSet<string> { "00001" },
        Accounts: new HashSet<string> { "4000" },
        Departments: new HashSet<string> { "@" },
        Bases: new HashSet<string> { "A" },
        BudgetTypes: new HashSet<string> { "OP" });

    private static BudgetRow Row(int line, string period = "202401") => new()
    {
        LineNumber = line, PERIOD = period, ENTITYID = " 00001 ", ACCTNUM = "4000",
        DEPARTMENT = "@", BASIS = "a", BUDTYPE = "op", ACTIVITY = "10",
    };

    private static ImportErrors Validate(params BudgetRow[] rows)
    {
        foreach (var r in rows) BudgetImport.Normalize(r);
        return BudgetImport.Validate(rows, s_lookups);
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
    public void Missing_fields_are_reported_without_lookup_noise()
    {
        var messages = Validate(new BudgetRow { LineNumber = 5 }).Select(e => e.Message).ToList();

        Assert.Equal(6, messages.Count);
        Assert.All(messages, m => Assert.EndsWith("is required.", m, StringComparison.Ordinal));
    }
}
