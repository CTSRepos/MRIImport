namespace MRIImport.Core.Common;

/// <summary>
/// Helpers for turning reference lists loaded from MRI into hash-based lookups.
/// Comparisons are ordinal (exact match), as in the original list scans.
/// </summary>
public static class ReferenceLookups
{
    public static HashSet<string> ToKeySet<T>(this IEnumerable<T> source, Func<T, string?> key) =>
        new(source.Select(key).OfType<string>(), StringComparer.Ordinal);

    /// <summary>Builds a dictionary keyed by <paramref name="key"/>; the first item wins on duplicates.</summary>
    public static Dictionary<string, T> ToKeyDictionary<T>(this IEnumerable<T> source, Func<T, string?> key)
    {
        var dict = new Dictionary<string, T>(StringComparer.Ordinal);
        foreach (var item in source)
        {
            if (key(item) is { } k)
                dict.TryAdd(k, item);
        }
        return dict;
    }

    public static bool Has(this IReadOnlySet<string> set, string? value) =>
        value is not null && set.Contains(value);

    public static T? Find<T>(this IReadOnlyDictionary<string, T> dict, string? key) where T : class =>
        key is not null && dict.TryGetValue(key, out var value) ? value : null;
}
