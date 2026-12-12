using System.Globalization;
using System.Text;
using ClosedXML.Excel;
using Microsoft.Extensions.Logging;
using MRIImport.Core.Abstractions;

namespace MRIImport.Core.Files;

/// <summary>
/// Parses an XLSX or CSV import file into typed rows.
/// <list type="bullet">
///   <item>XLSX: reads the worksheet named <c>IMPORT</c>; the file is rejected if it is missing.</item>
///   <item>CSV: reads every line.</item>
///   <item>Row 1 is the header row; column names map onto properties case-insensitively.
///         Unknown columns are ignored and completely empty rows are skipped.</item>
/// </list>
/// </summary>
public sealed partial class ImportFileReader(ILogger<ImportFileReader> logger)
{
    public const string WorksheetName = "IMPORT";

    /// <summary>Reads the file. Throws <see cref="ImportFileException"/> on any read or parse failure.</summary>
    public List<T> Read<T>(string filePath) where T : IMRITable, new()
    {
        var rows = Path.GetExtension(filePath).ToLowerInvariant() switch
        {
            ".xlsx" or ".xls" => ReadXlsx<T>(filePath),
            ".csv" => ReadCsv<T>(filePath),
            var ext => throw new ImportFileException(
                $"Unsupported file type '{ext}'. Only .xlsx, .xls, and .csv are accepted.")
        };

        LogRead(rows.Count, typeof(T).Name, filePath);
        return rows;
    }

    // ── XLSX ─────────────────────────────────────────────────────────────────

    private List<T> ReadXlsx<T>(string filePath) where T : IMRITable, new()
    {
        try
        {
            using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);

            // Read the values Excel cached in the file rather than recalculating:
            // ClosedXML's formula engine can fail on functions it does not support.
            using var workbook = new XLWorkbook(stream, new LoadOptions { RecalculateAllFormulas = false });

            var sheet = workbook.Worksheets
                .FirstOrDefault(ws => ws.Name.Equals(WorksheetName, StringComparison.OrdinalIgnoreCase))
                ?? throw new ImportFileException(
                    $"The uploaded workbook does not contain a worksheet named '{WorksheetName}'. " +
                    "Please use the provided template.");

            var lastRow = sheet.LastRowUsed()?.RowNumber() ?? 0;
            if (lastRow < 2)
                throw new ImportFileException($"The {WorksheetName} worksheet contains no data rows.");

            var headers = new Dictionary<int, string>();
            var lastCol = sheet.LastColumnUsed()?.ColumnNumber() ?? 0;
            for (var col = 1; col <= lastCol; col++)
            {
                var header = sheet.Row(1).Cell(col).GetString().Trim().ToUpperInvariant();
                if (header.Length > 0)
                    headers[col] = header;
            }

            if (headers.Count == 0)
                throw new ImportFileException($"The {WorksheetName} worksheet header row appears to be empty.");

            var list = new List<T>();
            for (var row = 2; row <= lastRow; row++)
            {
                var record = new T { LineNumber = row };
                var hasData = false;

                foreach (var (col, propName) in headers)
                {
                    var value = GetCellValueSafe(sheet.Row(row).Cell(col)).Trim();
                    if (value.Length > 0)
                    {
                        record.SetProperty(propName, value);
                        hasData = true;
                    }
                }

                if (hasData)
                    list.Add(record);
            }

            return list;
        }
        catch (ImportFileException)
        {
            throw;
        }
        catch (Exception ex)
        {
            LogReadFailed(ex, filePath);
            throw new ImportFileException($"Could not read the uploaded file: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Reads a cell without triggering formula recalculation. Formula cells return the value
    /// Excel cached in the file. Unreadable cells are treated as empty.
    /// </summary>
    private string GetCellValueSafe(IXLCell cell)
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
#pragma warning disable CA1031 // a bad cell must not abort the whole file
        catch (Exception ex)
#pragma warning restore CA1031
        {
            LogCellUnreadable(ex, cell.Address.ToString() ?? string.Empty);
            return string.Empty;
        }
    }

    // ── CSV ──────────────────────────────────────────────────────────────────

    private List<T> ReadCsv<T>(string filePath) where T : IMRITable, new()
    {
        try
        {
            var lines = File.ReadAllLines(filePath);
            if (lines.Length < 2)
                throw new ImportFileException("The CSV file contains no data rows.");

            var headers = ParseCsvLine(lines[0])
                .Select((h, i) => (Index: i, Name: h.Trim().ToUpperInvariant()))
                .Where(h => h.Name.Length > 0)
                .ToDictionary(h => h.Index, h => h.Name);

            var list = new List<T>();
            for (var i = 1; i < lines.Length; i++)
            {
                var fields = ParseCsvLine(lines[i]);
                var record = new T { LineNumber = i + 1 };
                var hasData = false;

                for (var col = 0; col < fields.Count; col++)
                {
                    if (!headers.TryGetValue(col, out var propName)) continue;
                    var value = fields[col].Trim();
                    if (value.Length > 0)
                    {
                        record.SetProperty(propName, value);
                        hasData = true;
                    }
                }

                if (hasData)
                    list.Add(record);
            }

            return list;
        }
        catch (ImportFileException)
        {
            throw;
        }
        catch (Exception ex)
        {
            LogReadFailed(ex, filePath);
            throw new ImportFileException($"Could not read the uploaded file: {ex.Message}", ex);
        }
    }

    /// <summary>Splits one CSV line, honouring quoted fields and escaped quotes (<c>""</c>).</summary>
    internal static List<string> ParseCsvLine(string line)
    {
        var fields = new List<string>();
        var current = new StringBuilder();
        var inQuotes = false;

        for (var i = 0; i < line.Length; i++)
        {
            var c = line[i];
            if (c == '"')
            {
                if (inQuotes && i + 1 < line.Length && line[i + 1] == '"')
                {
                    current.Append('"');
                    i++;
                }
                else
                {
                    inQuotes = !inQuotes;
                }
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

    [LoggerMessage(LogLevel.Information, "Read {Count} {Type} rows from {FilePath}")]
    private partial void LogRead(int count, string type, string filePath);

    [LoggerMessage(LogLevel.Error, "Error reading import file {FilePath}")]
    private partial void LogReadFailed(Exception ex, string filePath);

    [LoggerMessage(LogLevel.Warning, "Could not read cell {Address}; treating it as empty")]
    private partial void LogCellUnreadable(Exception ex, string address);
}
