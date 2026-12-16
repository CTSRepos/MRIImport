using System.IO.Compression;
using ClosedXML.Excel;
using MRIImport.Imports.Budget;
using MRIImport.Shared;
using static MRIImport.Tests.TestSupport;

namespace MRIImport.Tests;

public class SpreadsheetReaderTests
{
    [Fact]
    public void Csv_maps_columns_case_insensitively_and_ignores_unknown_columns()
    {
        using var file = new TempFile(".csv");
        File.WriteAllLines(file.Path,
        [
            "period,EntityId,Notes,ACCTNUM",
            "202401,00001,ignored,1000",
        ]);

        var rows = SpreadsheetReader.Read<BudgetRow>(file.Path);

        var row = Assert.Single(rows);
        Assert.Equal("202401", row.PERIOD);
        Assert.Equal("00001", row.ENTITYID);
        Assert.Equal("1000", row.ACCTNUM);
        Assert.Equal(2, row.LineNumber);
    }

    [Fact]
    public void Csv_skips_empty_rows_but_keeps_source_line_numbers()
    {
        using var file = new TempFile(".csv");
        File.WriteAllLines(file.Path, ["PERIOD,ENTITYID", "202401,A", ",", "202402,B"]);

        var rows = SpreadsheetReader.Read<BudgetRow>(file.Path);

        Assert.Equal([2, 4], rows.Select(r => r.LineNumber));
    }

    [Fact]
    public void Csv_rows_with_values_only_in_other_columns_are_blank()
    {
        using var file = new TempFile(".csv");
        File.WriteAllLines(file.Path,
        [
            "PERIOD,ENTITYID,Notes,",
            "202401,A,,",
            ",,leftover note,",     // only a column the import doesn't read
            ",,,stray value",       // only a column with no header
            "\u200B,\u00A0,,",       // zero-width and non-breaking spaces
            "#N/A,#N/A,,",          // lookup formulas copied below the data
            "202402,B,,",
        ]);

        var rows = SpreadsheetReader.Read<BudgetRow>(file.Path);

        Assert.Equal([2, 7], rows.Select(r => r.LineNumber));
    }

    [Fact]
    public void Excel_error_in_a_row_with_data_is_kept_for_validation()
    {
        using var file = new TempFile(".csv");
        File.WriteAllLines(file.Path, ["PERIOD,ENTITYID", "202401,#N/A"]);

        var row = Assert.Single(SpreadsheetReader.Read<BudgetRow>(file.Path));
        Assert.Equal("#N/A", row.ENTITYID);
    }

    [Fact]
    public void Invisible_characters_are_removed_from_values() =>
        Assert.Equal("00001", SpreadsheetReader.Clean(" \u200B00001\uFEFF "));

    [Fact]
    public void Xlsx_blank_rows_are_skipped()
    {
        using var file = new TempFile(".xlsx");
        using (var wb = new XLWorkbook())
        {
            var ws = wb.AddWorksheet("IMPORT");
            ws.Cell(1, 1).Value = "PERIOD";
            ws.Cell(1, 2).Value = "ENTITYID";
            ws.Cell(1, 3).Value = "Notes";
            ws.Cell(2, 1).Value = "202401";
            ws.Cell(2, 2).Value = "A";
            // Row 3 is empty, row 4 only formatted.
            ws.Row(4).Style.Fill.BackgroundColor = XLColor.Yellow;
            ws.Cell(5, 3).Value = "leftover note";
            ws.Cell(6, 1).Value = "  ";
            ws.Cell(6, 2).Value = "\u200B";
            ws.Cell(7, 1).Value = XLError.NoValueAvailable;
            ws.Cell(7, 2).Value = XLError.CellReference;
            ws.Cell(8, 1).Value = "202402";
            ws.Cell(8, 2).Value = "B";
            ws.Cell(20, 3).Value = "total";
            wb.SaveAs(file.Path);
        }

        var rows = SpreadsheetReader.Read<BudgetRow>(file.Path);

        Assert.Equal([2, 8], rows.Select(r => r.LineNumber));
    }

    [Theory]
    [InlineData("a,b,c", new[] { "a", "b", "c" })]
    [InlineData("\"a,b\",c", new[] { "a,b", "c" })]
    [InlineData("\"say \"\"hi\"\"\",x", new[] { "say \"hi\"", "x" })]
    [InlineData("a,,c", new[] { "a", "", "c" })]
    [InlineData("", new[] { "" })]
    public void ParseCsvLine_handles_quotes(string line, string[] expected) =>
        Assert.Equal(expected, SpreadsheetReader.ParseCsvLine(line));

    [Fact]
    public void Csv_with_only_a_header_is_rejected()
    {
        using var file = new TempFile(".csv");
        File.WriteAllLines(file.Path, ["PERIOD,ENTITYID"]);

        var ex = Assert.Throws<ImportFileException>(() => SpreadsheetReader.Read<BudgetRow>(file.Path));
        Assert.Contains("no data rows", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void File_whose_data_rows_are_all_empty_is_rejected()
    {
        using var file = new TempFile(".csv");
        File.WriteAllLines(file.Path, ["PERIOD,ENTITYID", ",", " , "]);

        var ex = Assert.Throws<ImportFileException>(() => SpreadsheetReader.Read<BudgetRow>(file.Path));
        Assert.Equal("The import file contained no data rows.", ex.Message);
    }

    [Fact]
    public void Unsupported_extension_is_rejected()
    {
        var ex = Assert.Throws<ImportFileException>(() => SpreadsheetReader.Read<BudgetRow>("data.txt"));
        Assert.Contains("Unsupported file type '.txt'", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Xlsx_reads_the_IMPORT_sheet_including_cached_formula_values()
    {
        using var file = new TempFile(".xlsx");
        using (var wb = new XLWorkbook())
        {
            wb.AddWorksheet("Instructions").Cell(1, 1).Value = "ignore me";
            var ws = wb.AddWorksheet("import");
            ws.Cell(1, 1).Value = "ENTITYID";
            ws.Cell(1, 2).Value = "ACTIVITY";
            ws.Cell(2, 1).Value = "00001";
            ws.Cell(2, 2).FormulaA1 = "100+25";
            ws.Cell(3, 1).Value = "00002";
            ws.Cell(3, 2).Value = -40;
            wb.SaveAs(file.Path);
        }

        // ClosedXML saves formulas without a cached result; Excel always stores one (<v>).
        // Add it by hand so the file looks like one saved by Excel. The cached value (125.5)
        // deliberately differs from what the formula would compute, proving it is not recalculated.
        AddCachedValue(file.Path, "<x:f>100+25</x:f>", "125.5");

        var rows = SpreadsheetReader.Read<BudgetRow>(file.Path);

        Assert.Equal(2, rows.Count);
        Assert.Equal(("00001", "125.5", 2), (rows[0].ENTITYID, rows[0].ACTIVITY, rows[0].LineNumber));
        Assert.Equal(("00002", "-40", 3), (rows[1].ENTITYID, rows[1].ACTIVITY, rows[1].LineNumber));
    }

    [Fact]
    public void Xlsx_lookup_formulas_showing_errors_below_the_data_are_skipped()
    {
        using var file = new TempFile(".xlsx");
        using (var wb = new XLWorkbook())
        {
            var ws = wb.AddWorksheet("IMPORT");
            ws.Cell(1, 1).Value = "PERIOD";
            ws.Cell(1, 2).Value = "ENTITYID";
            ws.Cell(2, 1).Value = "202401";
            ws.Cell(2, 2).Value = "A";
            ws.Cell(3, 1).FormulaA1 = "VLOOKUP(Z3,Z:Z,1,FALSE)";
            ws.Cell(3, 2).FormulaA1 = "VLOOKUP(Z3,Z:Z,2,FALSE)";
            wb.SaveAs(file.Path);
        }

        // As Excel saves them: the formula's cached result is the error #N/A.
        AddCachedError(file.Path, "<x:f>VLOOKUP(Z3,Z:Z,1,FALSE)</x:f>");
        AddCachedError(file.Path, "<x:f>VLOOKUP(Z3,Z:Z,2,FALSE)</x:f>");

        var row = Assert.Single(SpreadsheetReader.Read<BudgetRow>(file.Path));
        Assert.Equal(2, row.LineNumber);
    }

    private static void AddCachedError(string xlsxPath, string formulaXml)
    {
        using var zip = ZipFile.Open(xlsxPath, ZipArchiveMode.Update);
        var entry = zip.Entries.Single(e => e.FullName.StartsWith("xl/worksheets/", StringComparison.Ordinal)
                                            && ReadEntry(e).Contains(formulaXml, StringComparison.Ordinal));
        var xml = ReadEntry(entry);
        var at = xml.IndexOf(formulaXml, StringComparison.Ordinal);
        var cellStart = xml.LastIndexOf("<x:c ", at, StringComparison.Ordinal);
        xml = xml[..at] + formulaXml + "<x:v>#N/A</x:v>" + xml[(at + formulaXml.Length)..];
        xml = xml[..cellStart] + "<x:c t=\"e\" " + xml[(cellStart + "<x:c ".Length)..];
        var name = entry.FullName;
        entry.Delete();
        using var writer = new StreamWriter(zip.CreateEntry(name).Open());
        writer.Write(xml);
    }

    private static void AddCachedValue(string xlsxPath, string formulaXml, string cachedValue)
    {
        using var zip = ZipFile.Open(xlsxPath, ZipArchiveMode.Update);
        var entry = zip.Entries.Single(e => e.FullName.StartsWith("xl/worksheets/", StringComparison.Ordinal)
                                            && ReadEntry(e).Contains(formulaXml, StringComparison.Ordinal));
        var xml = ReadEntry(entry).Replace(formulaXml, $"{formulaXml}<x:v>{cachedValue}</x:v>", StringComparison.Ordinal);
        var name = entry.FullName;
        entry.Delete();
        using var writer = new StreamWriter(zip.CreateEntry(name).Open());
        writer.Write(xml);
    }

    private static string ReadEntry(ZipArchiveEntry entry)
    {
        using var reader = new StreamReader(entry.Open());
        return reader.ReadToEnd();
    }

    [Fact]
    public void Xlsx_without_an_IMPORT_sheet_is_rejected()
    {
        using var file = new TempFile(".xlsx");
        using (var wb = new XLWorkbook())
        {
            wb.AddWorksheet("Sheet1").Cell(1, 1).Value = "PERIOD";
            wb.SaveAs(file.Path);
        }

        var ex = Assert.Throws<ImportFileException>(() => SpreadsheetReader.Read<BudgetRow>(file.Path));
        Assert.Contains("worksheet named 'IMPORT'", ex.Message, StringComparison.Ordinal);
    }
}
