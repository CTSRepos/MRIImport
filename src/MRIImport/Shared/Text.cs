using System.Globalization;

namespace MRIImport.Shared;

/// <summary>
/// String helpers used by validation (replacements for the original CTSCore.dll helpers).
/// Dates and numbers parse with the server's culture, as they always have.
/// </summary>
public static class Text
{
    public static bool IsBlank(this string? value) => string.IsNullOrWhiteSpace(value);

    public static bool IsNumeric(this string? value) => decimal.TryParse(value, out _);

    public static bool IsDate(this string? value) => DateTime.TryParse(value, out _);

    public static string Left(this string? value, int length) =>
        string.IsNullOrEmpty(value) ? string.Empty : value.Length <= length ? value : value[..length];

    public static string Right(this string? value, int length) =>
        string.IsNullOrEmpty(value) ? string.Empty : value.Length <= length ? value : value[^length..];

    /// <summary>Trims and upper-cases; null becomes "".</summary>
    public static string TrimUpper(this string? value) => (value ?? string.Empty).Trim().ToUpperInvariant();

    /// <summary>Trims and upper-cases; null or blank becomes null.</summary>
    public static string? TrimUpperOrNull(this string? value) =>
        value.IsBlank() ? null : value!.Trim().ToUpperInvariant();

    /// <summary>"1 row" / "2 rows".</summary>
    public static string Plural(int count, string singular, string plural) => count == 1 ? singular : plural;

    /// <summary>True if <paramref name="value"/> is not null and is in <paramref name="set"/>.</summary>
    public static bool In(this string? value, IReadOnlySet<string> set) => value is not null && set.Contains(value);

    internal static string Invariant(this int value) => value.ToString(CultureInfo.InvariantCulture);
}
