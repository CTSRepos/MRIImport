using System.Collections.Concurrent;
using System.Reflection;
using MRIImport.Core.Abstractions;

namespace MRIImport.Core.Models;

/// <summary>
/// Base class for import row models. Maps spreadsheet columns onto the model's public
/// string properties by name (case-insensitive). Property lookups are cached per type.
/// </summary>
public abstract class MRITableBase : IMRITable
{
    private static readonly ConcurrentDictionary<Type, IReadOnlyDictionary<string, PropertyInfo>> s_columnMaps = new();

    public abstract string TableName { get; }

    public int LineNumber { get; set; }

    /// <summary>
    /// Sets a column value. Columns with no matching property are ignored,
    /// so import files may carry extra informational columns.
    /// </summary>
    public void SetProperty(string propertyName, string value)
    {
        if (ColumnMap(GetType()).TryGetValue(propertyName, out var prop))
            prop.SetValue(this, value);
    }

    public string? GetProperty(string propertyName) =>
        ColumnMap(GetType()).TryGetValue(propertyName, out var prop)
            ? prop.GetValue(this)?.ToString()
            : null;

    /// <summary>The data columns of <typeparamref name="T"/>, in declaration order.</summary>
    public static IReadOnlyCollection<PropertyInfo> GetDataProperties<T>() where T : MRITableBase =>
        GetDataProperties(typeof(T));

    private static List<PropertyInfo> GetDataProperties(Type type) =>
        type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.Name is not (nameof(TableName) or nameof(LineNumber))
                        && p.CanRead && p.CanWrite && p.PropertyType == typeof(string))
            .ToList();

    private static IReadOnlyDictionary<string, PropertyInfo> ColumnMap(Type type) =>
        s_columnMaps.GetOrAdd(type, t =>
            GetDataProperties(t).ToDictionary(p => p.Name, StringComparer.OrdinalIgnoreCase));
}
