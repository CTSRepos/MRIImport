namespace MRIImport.Shared;

/// <summary>What the page hands to an import: the saved file and who/where it is for.</summary>
/// <param name="FilePath">Full path of the saved upload.</param>
/// <param name="FileName">Original file name, as the user chose it.</param>
/// <param name="Database">The <c>db</c> query-string value: a connection string name.</param>
/// <param name="UserId">The MRI user, stamped on written rows.</param>
public sealed record ImportRequest(string FilePath, string FileName, string Database, string UserId);

/// <summary>
/// One validation error. <see cref="LineNumber"/> is the row in the file,
/// or 0 for an error about the whole file (e.g. an unbalanced journal REF).
/// </summary>
public sealed record ImportError(int LineNumber, string Message);

/// <summary>A list of validation errors with a shortcut for adding one against a row.</summary>
public sealed class ImportErrors : List<ImportError>
{
    public void Add(ImportRow row, string message) => Add(new ImportError(row.LineNumber, message));
}

/// <summary>The outcome of an import, shown by <see cref="ImportShell"/>.</summary>
public sealed class ImportResult
{
    public bool Success { get; private init; }

    public string Message { get; private init; } = string.Empty;

    public IReadOnlyList<ImportError> Errors { get; private init; } = [];

    /// <summary>Exception text, shown in an expandable "Technical details" panel.</summary>
    public string? TechnicalDetail { get; private init; }

    public static ImportResult Ok(string message) =>
        new() { Success = true, Message = message };

    public static ImportResult Invalid(IReadOnlyList<ImportError> errors) =>
        new() { Message = "File not imported due to validation errors.", Errors = errors };

    public static ImportResult Failed(string message, string? technicalDetail = null) =>
        new() { Message = message, TechnicalDetail = technicalDetail };
}

/// <summary>The file cannot be read or has no usable data. The message is shown to the user.</summary>
public sealed class ImportFileException : Exception
{
    public ImportFileException() { }
    public ImportFileException(string message) : base(message) { }
    public ImportFileException(string message, Exception inner) : base(message, inner) { }
}
