using System.Text.Json;
using System.Text.Json.Serialization;

namespace MRIImport.Shared;

/// <summary>
/// One validation error. <see cref="LineNumber"/> is the row in the file,
/// or 0 for an error about the whole file (e.g. an unbalanced journal REF).
/// </summary>
public sealed record ImportError(int LineNumber, string Message);

/// <summary>The outcome of an import. The server's import API returns it as JSON; <see cref="ImportShell"/> shows it.</summary>
public sealed class ImportResult
{
    public bool Success { get; init; }

    public string Message { get; init; } = string.Empty;

    public IReadOnlyList<ImportError> Errors { get; init; } = [];

    /// <summary>Exception text, shown in an expandable "Technical details" panel.</summary>
    public string? TechnicalDetail { get; init; }

    public static ImportResult Ok(string message) =>
        new() { Success = true, Message = message };

    public static ImportResult Invalid(IReadOnlyList<ImportError> errors) =>
        new() { Message = "File not imported due to validation errors.", Errors = errors };

    public static ImportResult Failed(string message, string? technicalDetail = null) =>
        new() { Message = message, TechnicalDetail = technicalDetail };
}

/// <summary>Shown in the page footer and used for the upload size limit.</summary>
public sealed record ServerInfo(string Server, string Build, long MaxUploadBytes);

/// <summary>Compile-time JSON for the API types (WebAssembly is trimmed, so no reflection).</summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(ImportResult))]
[JsonSerializable(typeof(ServerInfo))]
public sealed partial class ApiJson : JsonSerializerContext;
