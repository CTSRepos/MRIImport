using MRIImport.Imports.TenantCharges;
using MRIImport.Shared;

namespace MRIImport.Tests;

public class TenantChargesImportTests
{
    private static readonly TenantChargesImport.Lookups s_lookups = new(
        Buildings: new HashSet<string> { "B1" },
        Leases: new HashSet<(string, string)> { ("B1", "L1") },
        IncomeCategories: new HashSet<string> { "RNT" });

    private static TenantChargeRow Row(int line, string lease) => new()
    {
        LineNumber = line, ITEM = "1", BLDGID = "b1", LEASID = lease, INCCAT = "rnt", TRANAMT = "5", TRANDATE = "1/1/2024",
    };

    [Fact]
    public void Valid_row_passes_and_lease_must_belong_to_building()
    {
        TenantChargeRow[] rows = [Row(2, "l1"), Row(3, "l2")];
        foreach (var r in rows) TenantChargesImport.Normalize(r);

        Assert.Equal(
            [new ImportError(3, "Lease 'L2' is invalid for building 'B1'.")],
            TenantChargesImport.Validate(rows, s_lookups));
    }

    [Fact]
    public void Bad_amount_date_and_item_are_reported()
    {
        var row = Row(2, "l1");
        row.TRANAMT = "x";
        row.TRANDATE = "someday";
        row.ITEM = " ";
        TenantChargesImport.Normalize(row);

        Assert.Equal(
            ["Transaction amount is missing or not a valid number.", "Transaction date 'someday' is not a valid date.", "ITEM is required."],
            TenantChargesImport.Validate([row], s_lookups).Select(e => e.Message));
    }
}
