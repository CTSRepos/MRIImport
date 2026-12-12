namespace MRIImport.Shared;

// ImportResult and ImportError live in MRIImport.Client (Shared/ImportResult.cs): the browser shows them.

/// <summary>What the page hands to an import: the saved file and who/where it is for.</summary>
/// <param name="FilePath">Full path of the saved upload.</param>
/// <param name="FileName">Original file name, as the user chose it.</param>
/// <param name="Database">The <c>db</c> query-string value: a connection string name.</param>
/// <param name="UserId">The MRI user, stamped on written rows.</param>
public sealed record ImportRequest(string FilePath, string FileName, string Database, string UserId);

/// <summary>A list of validation errors with a shortcut for adding one against a row.</summary>
public sealed class ImportErrors : List<ImportError>
{
    public void Add(ImportRow row, string message) => Add(new ImportError(row.LineNumber, message));
}

/// <summary>The file cannot be read or has no usable data. The message is shown to the user.</summary>
public sealed class ImportFileException : Exception
{
    public ImportFileException() { }
    public ImportFileException(string message) : base(message) { }
    public ImportFileException(string message, Exception inner) : base(message, inner) { }
}
