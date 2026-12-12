namespace MRIImport.Core.Abstractions;

/// <summary>
/// A row of an import file that maps onto an MRI database table.
/// Spreadsheet columns are mapped onto properties by name (case-insensitive).
/// </summary>
public interface IMRITable
{
    /// <summary>The target MRI database table name.</summary>
    string TableName { get; }

    /// <summary>The source file row number, used for error reporting.</summary>
    int LineNumber { get; set; }

    /// <summary>Sets a property by column name. Unknown columns are ignored.</summary>
    void SetProperty(string propertyName, string value);

    /// <summary>Gets a property value by column name, or null if there is no such property.</summary>
    string? GetProperty(string propertyName);
}
