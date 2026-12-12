using Microsoft.Extensions.Configuration;
using MRIImport.Core.Data;
using MRIImport.Core.Models;

namespace MRIImport.Core.Tests;

public class ModelAndDataTests
{
    [Fact]
    public void SetProperty_is_case_insensitive_and_ignores_unknown_columns()
    {
        var row = new MRIJournal();
        row.SetProperty("user_defined_val20", "x");
        row.SetProperty("NoSuchColumn", "y");
        row.SetProperty("LineNumber", "99"); // not a data column

        Assert.Equal("x", row.USER_DEFINED_VAL20);
        Assert.Equal("x", row.GetProperty("USER_DEFINED_VAL20"));
        Assert.Null(row.GetProperty("NoSuchColumn"));
        Assert.Equal(0, row.LineNumber);
    }

    [Fact]
    public void BuildInsertSql_lists_every_data_column_in_order()
    {
        Assert.Equal(
            "INSERT INTO BUDGETS (PERIOD, ENTITYID, DEPARTMENT, ACCTNUM, BASIS, BUDTYPE, ACTIVITY, LASTDATE, USERID, LOCKED) " +
            "VALUES (@PERIOD, @ENTITYID, @DEPARTMENT, @ACCTNUM, @BASIS, @BUDTYPE, @ACTIVITY, @LASTDATE, @USERID, @LOCKED)",
            MriDb.BuildInsertSql<MRIBudget>());

        var journalSql = MriDb.BuildInsertSql<MRIJournal>();
        Assert.StartsWith("INSERT INTO JOURNAL (PERIOD, REF, SOURCE,", journalSql, StringComparison.Ordinal);
        Assert.DoesNotContain("TableName", journalSql, StringComparison.Ordinal);
        Assert.DoesNotContain("LineNumber", journalSql, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(124, 6, "000124")]
    [InlineData(1, 6, "000001")]
    [InlineData(123456, 6, "123456")]
    [InlineData(124, 0, "124")] // field length not found in MRIField: no padding
    public void FormatSequenceId_pads_on_the_left(int sequence, int length, string expected) =>
        Assert.Equal(expected, MriDb.FormatSequenceId(sequence, length));

    [Theory]
    [InlineData("BCP_PROD", "prod")]
    [InlineData("UNKNOWN", "default")]
    [InlineData(null, "default")]
    [InlineData("", "default")]
    public void ConnectionStringResolver_falls_back_to_DEFAULT(string? db, string expected)
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:BCP_PROD"] = "prod",
            ["ConnectionStrings:DEFAULT"] = "default",
        }).Build();

        Assert.Equal(expected, new ConnectionStringResolver(config).Resolve(db));
    }

    [Fact]
    public void ConnectionStringResolver_throws_when_nothing_is_configured()
    {
        var config = new ConfigurationBuilder().Build();
        Assert.Throws<InvalidOperationException>(() => new ConnectionStringResolver(config).Resolve("X"));
    }
}
