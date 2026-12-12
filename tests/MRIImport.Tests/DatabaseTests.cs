using Microsoft.Extensions.Configuration;
using MRIImport.Imports.Budget;
using MRIImport.Imports.Journal;
using MRIImport.Shared;

namespace MRIImport.Tests;

public class DatabaseTests
{
    [Fact]
    public void InsertSql_lists_every_column_in_order()
    {
        Assert.Equal(
            "INSERT INTO BUDGETS (PERIOD, ENTITYID, DEPARTMENT, ACCTNUM, BASIS, BUDTYPE, ACTIVITY, LASTDATE, USERID, LOCKED) " +
            "VALUES (@PERIOD, @ENTITYID, @DEPARTMENT, @ACCTNUM, @BASIS, @BUDTYPE, @ACTIVITY, @LASTDATE, @USERID, @LOCKED)",
            Database.InsertSql<BudgetRow>("BUDGETS"));

        var journal = Database.InsertSql<JournalRow>("JOURNAL");
        Assert.StartsWith("INSERT INTO JOURNAL (PERIOD, REF, SOURCE,", journal, StringComparison.Ordinal);
        Assert.DoesNotContain("LineNumber", journal, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(124, 6, "000124")]
    [InlineData(1, 6, "000001")]
    [InlineData(123456, 6, "123456")]
    [InlineData(124, 0, "124")] // field length not found in MRIField: no padding
    public void FormatSequenceId_pads_on_the_left(int sequence, int length, string expected) =>
        Assert.Equal(expected, Database.FormatSequenceId(sequence, length));

    [Theory]
    [InlineData("BCP_PROD", "prod")]
    [InlineData("UNKNOWN", "default")]
    [InlineData(null, "default")]
    [InlineData("", "default")]
    public void GetConnectionString_falls_back_to_DEFAULT(string? db, string expected) =>
        Assert.Equal(expected, new Database(Config(("BCP_PROD", "prod"), ("DEFAULT", "default"))).GetConnectionString(db));

    [Fact]
    public void GetConnectionString_throws_when_nothing_is_configured() =>
        Assert.Throws<InvalidOperationException>(() => new Database(Config()).GetConnectionString("X"));

    private static IConfiguration Config(params (string Name, string Value)[] connectionStrings) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(connectionStrings.Select(c => new KeyValuePair<string, string?>($"ConnectionStrings:{c.Name}", c.Value)))
            .Build();
}
