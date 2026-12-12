namespace MRIImport.Core.Common;

/// <summary>The outcome of an import.</summary>
public sealed class ImportResult
{
    /// <summary>True if the import completed successfully.</summary>
    public bool Success { get; init; }

    /// <summary>Success or failure summary shown to the user.</summary>
    public string Message { get; init; } = string.Empty;

    /// <summary>Per-row validation errors. Empty unless validation failed.</summary>
    public IReadOnlyList<ImportError> ValidationErrors { get; init; } = [];

    /// <summary>Technical detail for non-validation failures (shown in an expandable panel).</summary>
    public string? TechnicalDetail { get; init; }

    public static ImportResult Succeeded(string message) =>
        new() { Success = true, Message = message };

    public static ImportResult Failed(string message, string? technicalDetail = null) =>
        new() { Success = false, Message = message, TechnicalDetail = technicalDetail };

    public static ImportResult ValidationFailed(string message, IReadOnlyList<ImportError> errors) =>
        new() { Success = false, Message = message, ValidationErrors = errors };
}

/// <summary>
/// A single validation error. <see cref="LineNumber"/> is the source file row,
/// or 0 for errors that apply to the whole file (e.g. an unbalanced journal REF).
/// </summary>
public sealed record ImportError(int LineNumber, string Message);
