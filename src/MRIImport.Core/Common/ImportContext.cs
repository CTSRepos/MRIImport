namespace MRIImport.Core.Common;

/// <summary>Everything a handler needs to run one import.</summary>
public sealed class ImportContext
{
    /// <summary>Full path to the saved import file on disk.</summary>
    public required string FilePath { get; init; }

    /// <summary>Original file name as uploaded by the user.</summary>
    public required string OriginalFileName { get; init; }

    /// <summary>MRI user ID passed in on the query string; stamped on written rows.</summary>
    public required string UserId { get; init; }

    /// <summary>Connection string of the target MRI database.</summary>
    public required string ConnectionString { get; init; }

    /// <summary>Import-specific inputs from the page (e.g. batch date for CMMisc).</summary>
    public IReadOnlyDictionary<string, string> ExtraParameters { get; init; } =
        new Dictionary<string, string>();

    /// <summary>Returns an extra parameter, or null if it was not supplied.</summary>
    public string? GetParameter(string key) =>
        ExtraParameters.TryGetValue(key, out var value) ? value : null;
}
