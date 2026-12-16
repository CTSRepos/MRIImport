using System.Globalization;
using System.Reflection;
using System.Text;
using ClosedXML.Excel;

namespace MRIImport.Shared;

/// <summary>
/// Reads an XLSX or CSV import file into rows of <typeparamref name="T"/>.
/// <list type="bullet">
///   <item>XLSX: the worksheet named <c>IMPORT</c>. Formula cells use the value Excel cached in the file.</item>
///   <item>CSV: comma-separated, quoted fields allowed.</item>
///   <item>Row 1 holds column names, matched to properties ignoring case; unknown columns are ignored.</item>
///   <item>
///     Blank rows are skipped: rows where every column the import reads is empty, spaces, invisible
///     characters or an Excel error such as <c>#N/A</c> (lookup formulas copied below the data).
///     Values in other columns (notes, totals) don't count. A file with no data rows is rejected.
///   </item>
/// </list>
/// Throws <see cref="ImportFileException"/> with a user-facing message when the file is unusable.
/// </summary>
public static class SpreadsheetReader
{
    public const string WorksheetName = "IMPORT";

    public static List<T> Read<T>(string filePath) where T : ImportRow, new()
    {
        var columns = ImportRow.ColumnsOf(typeof(T)).ToDictionary(p => p.Name, StringComparer.OrdinalIgnoreCase);

        List<T> rows;
        try
        {
            rows = Path.GetExtension(filePath).ToLowerInvariant() switch
            {
                ".xlsx" or ".xls" => ReadXlsx<T>(filePath, columns),
                ".csv" => ReadCsv<T>(filePath, columns),
                var ext => throw new ImportFileException(
                    $"Unsupported file type '{ext}'. Only .xlsx, .xls, and .csv are accepted."),
            };
        }
        catch (ImportFileException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new ImportFileException($"Could not read the uploaded file: {ex.Message}", ex);
        }

        return rows.Count > 0 ? rows : throw new ImportFileException("The import file contained no data rows.");
    }

    private static List<T> ReadXlsx<T>(string filePath, Dictionary<string, PropertyInfo> columns) where T : ImportRow, new()
    {
        using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);

        // Don't recalculate: ClosedXML's formula engine fails on functions it doesn't support.
        using var workbook = new XLWorkbook(stream, new LoadOptions { RecalculateAllFormulas = false });

        var sheet = workbook.Worksheets.FirstOrDefault(ws => ws.Name.Equals(WorksheetName, StringComparison.OrdinalIgnoreCase))
            ?? throw new ImportFileException(
                $"The uploaded workbook does not contain a worksheet named '{WorksheetName}'. Please use the provided template.");

        var lastRow = sheet.LastRowUsed()?.RowNumber() ?? 0;
        if (lastRow < 2)
            throw new ImportFileException($"The {WorksheetName} worksheet contains no data rows.");

        var header = Enumerable.Range(1, sheet.LastColumnUsed()?.ColumnNumber() ?? 0)
            .Select(col => sheet.Row(1).Cell(col).GetString().Trim())
            .ToList();
        if (header.All(h => h.Length == 0))
            throw new ImportFileException($"The {WorksheetName} worksheet header row appears to be empty.");

        var rows = new List<T>();
        for (var row = 2; row <= lastRow; row++)
        {
            var values = Enumerable.Range(1, header.Count).Select(col => CellText(sheet.Row(row).Cell(col)));
            if (ToRow<T>(row, header, values, columns) is { } record)
                rows.Add(record);
        }
        return rows;
    }

    /// <summary>A cell's text; formula cells give the value Excel cached. Unreadable cells are empty.</summary>
    private static string CellText(IXLCell cell)
    {
        try
        {
            if (!cell.HasFormula)
                return cell.GetString();

            var cached = cell.CachedValue;
            return cached.IsText ? cached.GetText()
                 : cached.IsNumber ? cached.GetNumber().ToString(CultureInfo.CurrentCulture)
                 : cached.IsBoolean ? cached.GetBoolean().ToString(CultureInfo.CurrentCulture)
                 : cached.IsBlank ? string.Empty
                 : cached.ToString(CultureInfo.CurrentCulture);
        }
#pragma warning disable CA1031 // one bad cell must not abort the whole file
        catch (Exception)
#pragma warning restore CA1031
        {
            return string.Empty;
        }
    }

    private static List<T> ReadCsv<T>(string filePath, Dictionary<string, PropertyInfo> columns) where T : ImportRow, new()
    {
        var lines = File.ReadAllLines(filePath);
        if (lines.Length < 2)
            throw new ImportFileException("The CSV file contains no data rows.");

        var header = ParseCsvLine(lines[0]).Select(h => h.Trim()).ToList();

        var rows = new List<T>();
        for (var i = 1; i < lines.Length; i++)
        {
            if (ToRow<T>(i + 1, header, ParseCsvLine(lines[i]), columns) is { } record)
                rows.Add(record);
        }
        return rows;
    }

    /// <summary>Builds a row from one line of values, or returns null if the row is blank.</summary>
    private static T? ToRow<T>(int lineNumber, List<string> header, IEnumerable<string> values,
                               Dictionary<string, PropertyInfo> columns) where T : ImportRow, new()
    {
        var row = new T { LineNumber = lineNumber };
        var hasData = false;

        foreach (var (name, raw) in header.Zip(values))
        {
            // Only the import's own columns count; anything else (notes, totals, no header) is ignored.
            if (!columns.TryGetValue(name, out var property)) continue;

            var value = Clean(raw);
            if (value.Length == 0) continue;

            property.SetValue(row, value);
            hasData |= !IsExcelError(value);
        }

        return hasData ? row : null;
    }

    /// <summary>Characters that don't show in Excel but would make a cell non-empty (or break a code lookup).</summary>
    private static readonly System.Buffers.SearchValues<char> s_invisible =
        System.Buffers.SearchValues.Create("\u200B\u200C\u200D\u2060\uFEFF\u00AD");

    /// <summary>The value trimmed, without invisible characters.</summary>
    internal static string Clean(string raw)
    {
        var value = raw.Trim();
        if (value.AsSpan().IndexOfAny(s_invisible) < 0)
            return value;

        return string.Concat(value.Where(c => !s_invisible.Contains(c))).Trim();
    }

    private static readonly HashSet<string> s_excelErrors = new(StringComparer.OrdinalIgnoreCase)
    {
        "#N/A", "#REF!", "#VALUE!", "#DIV/0!", "#NAME?", "#NULL!", "#NUM!", "#SPILL!", "#CALC!", "#GETTING_DATA", "#FIELD!",
    };

    /// <summary>
    /// An Excel error such as #N/A. A row with nothing else in it is blank (a lookup formula copied
    /// below the data); in a row with data, the error stays and validation reports it.
    /// </summary>
    internal static bool IsExcelError(string value) => s_excelErrors.Contains(value);

    /// <summary>Splits one CSV line, honouring quoted fields and escaped quotes (<c>""</c>).</summary>
    internal static List<string> ParseCsvLine(string line)
    {
        var fields = new List<string>();
        var current = new StringBuilder();
        var inQuotes = false;

        for (var i = 0; i < line.Length; i++)
        {
            var c = line[i];
            if (c == '"' && inQuotes && i + 1 < line.Length && line[i + 1] == '"')
            {
                current.Append('"');
                i++;
            }
            else if (c == '"')
            {
                inQuotes = !inQuotes;
            }
            else if (c == ',' && !inQuotes)
            {
                fields.Add(current.ToString());
                current.Clear();
            }
            else
            {
                current.Append(c);
            }
        }

        fields.Add(current.ToString());
        return fields;
    }
}
