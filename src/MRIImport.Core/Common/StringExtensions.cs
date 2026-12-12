namespace MRIImport.Core.Common;

/// <summary>
/// Native .NET replacements for the CTSCore.dll string helpers used by the original application.
/// Parsing uses the current culture, as the original did.
/// </summary>
public static class StringExtensions
{
    /// <summary>Returns the leftmost <paramref name="length"/> characters.</summary>
    public static string Left(this string? value, int length)
    {
        if (string.IsNullOrEmpty(value)) return string.Empty;
        return value.Length <= length ? value : value[..length];
    }

    /// <summary>Returns the rightmost <paramref name="length"/> characters.</summary>
    public static string Right(this string? value, int length)
    {
        if (string.IsNullOrEmpty(value)) return string.Empty;
        return value.Length <= length ? value : value[^length..];
    }

    /// <summary>True if the string is null, empty or whitespace.</summary>
    public static bool IsBlank(this string? value) => string.IsNullOrWhiteSpace(value);

    /// <summary>True if the string parses as a decimal number.</summary>
    public static bool IsNumeric(this string? value) => decimal.TryParse(value, out _);

    /// <summary>True if the string parses as a date.</summary>
    public static bool IsDate(this string? value) => DateTime.TryParse(value, out _);

    /// <summary>Trims and upper-cases; null becomes an empty string.</summary>
    public static string TrimUpper(this string? value) => (value ?? string.Empty).Trim().ToUpperInvariant();

    /// <summary>Trims and upper-cases; null or blank becomes null.</summary>
    public static string? TrimUpperOrNull(this string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim().ToUpperInvariant();
}
