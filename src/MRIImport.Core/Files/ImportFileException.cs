namespace MRIImport.Core.Files;

/// <summary>
/// The import file cannot be read or is structurally invalid.
/// Distinct from validation errors, which are per-row business-rule failures.
/// </summary>
public sealed class ImportFileException : Exception
{
    public ImportFileException() { }
    public ImportFileException(string message) : base(message) { }
    public ImportFileException(string message, Exception inner) : base(message, inner) { }
}
