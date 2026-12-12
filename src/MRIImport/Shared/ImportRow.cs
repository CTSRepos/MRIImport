using System.Collections.Concurrent;
using System.Reflection;

namespace MRIImport.Shared;

/// <summary>
/// Base for a spreadsheet row. Derived classes declare one public <c>string?</c> property per
/// column, named exactly like the MRI column; <see cref="SpreadsheetReader"/> fills them by
/// header name and <see cref="Database.InsertSql{T}"/> writes them back out.
/// </summary>
public abstract class ImportRow
{
    private static readonly ConcurrentDictionary<Type, PropertyInfo[]> s_columns = new();

    /// <summary>The row number in the source file, for error messages.</summary>
    public int LineNumber { get; set; }

    /// <summary>The column properties of a row type, in declaration order.</summary>
    internal static PropertyInfo[] ColumnsOf(Type rowType) =>
        s_columns.GetOrAdd(rowType, t => t
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.PropertyType == typeof(string) && p.CanRead && p.CanWrite)
            .ToArray());
}
