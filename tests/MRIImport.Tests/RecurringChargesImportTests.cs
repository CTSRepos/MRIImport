using MRIImport.Imports.RecurringCharges;
using MRIImport.Shared;

namespace MRIImport.Tests;

public class RecurringChargesImportTests
{
    private static readonly RecurringChargesImport.Lookups s_lookups = new(
        BuildingBillDates: new Dictionary<string, DateTime?> { ["B1"] = new DateTime(2024, 3, 1) },
        Leases: new HashSet<(string, string)> { ("B1", "L1") },
        IncomeCategories: new HashSet<string> { "RNT" },
        Departments: new HashSet<string> { "@" },
        RealTaxGroups: new HashSet<string>(),
        SqftTypes: new HashSet<string>());

    private static RecurringChargeRow Row(int line, string effDate) => new()
    {
        LineNumber = line, BLDGID = "b1", LEASID = "l1", INCCAT = "rnt", EFFDATE = effDate,
        FRQUENCY = "m", MFEXEMPT = "n", CHARGEDAY = "1", ADVANCE = "y", INEFFECT = "y", PROPOSED = "n",
        RTAXGRPID = "  ",
    };

    private static ImportErrors Validate(params RecurringChargeRow[] rows)
    {
        foreach (var r in rows) RecurringChargesImport.Normalize(r);
        return RecurringChargesImport.Validate(rows, s_lookups);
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
    public void Unknown_building_and_optional_codes_are_reported()
    {
        var row = Row(2, "4/1/2024");
        row.SQFTTYPE = "gla";
        row.BLDGID = "zz";

        var messages = Validate(row).Select(e => e.Message).ToList();

        Assert.Contains("Building 'ZZ' does not exist.", messages);
        Assert.Contains("Square foot type 'GLA' does not exist.", messages);
    }
}
