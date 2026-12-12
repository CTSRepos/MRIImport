using ClosedXML.Excel;
using MRIImport.Imports.Budget;
using MRIImport.Imports.Journal;
using MRIImport.Imports.RecurringCharges;
using MRIImport.Imports.TenantCharges;
using MRIImport.Shared;

namespace MRIImport.Tests;

/// <summary>
/// The downloadable templates in wwwroot/templates: each must have an Instructions sheet and an
/// IMPORT sheet whose columns the import understands, and its sample rows must read and validate.
/// </summary>
public class TemplateTests
{
    private static readonly string s_templates = FindTemplatesFolder();

    private static string FindTemplatesFolder()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "MRIImport.slnx")))
                return Path.Combine(dir.FullName, "src", "MRIImport", "wwwroot", "templates");
        }
        throw new DirectoryNotFoundException("Could not find MRIImport.slnx above the test output folder.");
    }

    private static string Template(string name) => Path.Combine(s_templates, name);

    [Theory]
    [InlineData("JOURNAL_UPLOAD_TEMPLATE.xlsx", typeof(JournalRow))]
    [InlineData("BUDGET_UPLOAD_TEMPLATE.xlsx", typeof(BudgetRow))]
    [InlineData("CMMISC_UPLOAD_TEMPLATE.xlsx", typeof(TenantChargeRow))]
    [InlineData("CMRECC_UPLOAD_TEMPLATE.xlsx", typeof(RecurringChargeRow))]
    public void Template_has_instructions_and_an_IMPORT_sheet_with_known_columns(string file, Type rowType)
    {
        using var workbook = new XLWorkbook(Template(file));

        Assert.Equal(["Instructions", "IMPORT"], workbook.Worksheets.Select(ws => ws.Name));

        var known = ImportRow.ColumnsOf(rowType).Select(p => p.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var header = workbook.Worksheet("IMPORT").Row(1).CellsUsed().Select(c => c.GetString()).ToList();
        Assert.NotEmpty(header);
        Assert.All(header, name => Assert.Contains(name, known));
    }

    [Fact]
    public void Journal_sample_rows_are_valid()
    {
        var rows = SpreadsheetReader.Read<JournalRow>(Template("JOURNAL_UPLOAD_TEMPLATE.xlsx"));
        foreach (var r in rows) JournalImport.Normalize(r);

        var lookups = new JournalImport.Lookups(
            Entities: rows.Select(r => r.ENTITYID!).Distinct()
                          .ToDictionary(e => e, e => new JournalImport.Entity { ENTITYID = e, CURPED = rows[0].PERIOD, MAXPD = rows[0].PERIOD }),
            Accounts: rows.Select(r => r.ACCTNUM!).Distinct()
                          .ToDictionary(a => a, a => new JournalImport.Account { ACCTNUM = a, JCREQ = "N" }),
            Departments: rows.Select(r => r.DEPARTMENT!).ToHashSet(),
            Jobs: new HashSet<string>(),
            Bases: rows.Select(r => r.BASIS!).ToHashSet());

        Assert.True(rows.Count > 1);
        Assert.Empty(JournalImport.Validate(rows, lookups));
    }

    [Fact]
    public void Budget_sample_rows_are_valid()
    {
        var rows = SpreadsheetReader.Read<BudgetRow>(Template("BUDGET_UPLOAD_TEMPLATE.xlsx"));
        foreach (var r in rows) BudgetImport.Normalize(r);

        var lookups = new BudgetImport.Lookups(
            Entities: rows.Select(r => r.ENTITYID!).ToHashSet(),
            Accounts: rows.Select(r => r.ACCTNUM!).ToHashSet(),
            Departments: rows.Select(r => r.DEPARTMENT!).ToHashSet(),
            Bases: rows.Select(r => r.BASIS!).ToHashSet(),
            BudgetTypes: rows.Select(r => r.BUDTYPE!).ToHashSet());

        Assert.True(rows.Count > 1);
        Assert.Empty(BudgetImport.Validate(rows, lookups));
    }

    [Fact]
    public void Tenant_charges_sample_rows_are_valid()
    {
        var rows = SpreadsheetReader.Read<TenantChargeRow>(Template("CMMISC_UPLOAD_TEMPLATE.xlsx"));
        foreach (var r in rows) TenantChargesImport.Normalize(r);

        var lookups = new TenantChargesImport.Lookups(
            Buildings: rows.Select(r => r.BLDGID!).ToHashSet(),
            Leases: rows.Select(r => (r.BLDGID!, r.LEASID!)).ToHashSet(),
            IncomeCategories: rows.Select(r => r.INCCAT!).ToHashSet());

        Assert.Equal("08310", rows[0].BLDGID); // leading zero kept
        Assert.Empty(TenantChargesImport.Validate(rows, lookups));
    }

    [Fact]
    public void Recurring_charges_sample_rows_are_valid()
    {
        var rows = SpreadsheetReader.Read<RecurringChargeRow>(Template("CMRECC_UPLOAD_TEMPLATE.xlsx"));
        foreach (var r in rows) RecurringChargesImport.Normalize(r);

        var lookups = new RecurringChargesImport.Lookups(
            BuildingBillDates: rows.Select(r => r.BLDGID!).Distinct().ToDictionary(b => b, _ => (DateTime?)null),
            Leases: rows.Select(r => (r.BLDGID!, r.LEASID!)).ToHashSet(),
            IncomeCategories: rows.Select(r => r.INCCAT!).ToHashSet(),
            Departments: rows.Where(r => r.DEPARTMENT is not null).Select(r => r.DEPARTMENT!).ToHashSet(),
            RealTaxGroups: new HashSet<string>(),
            SqftTypes: new HashSet<string>());

        Assert.True(rows.Count > 1);
        Assert.Empty(RecurringChargesImport.Validate(rows, lookups));
    }
}
