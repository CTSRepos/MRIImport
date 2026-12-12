namespace MRIImport.Core.Common;

/// <summary>
/// Application settings bound from the <c>ApplicationSettings</c> configuration section.
/// </summary>
public sealed class ImportOptions
{
    public const string SectionName = "ApplicationSettings";

    /// <summary>Folder (local or UNC) where uploaded files are kept for audit.</summary>
    public string FileSavePath { get; set; } = string.Empty;

    /// <summary>Largest file the upload control accepts, in bytes. Default 50 MB.</summary>
    public long MaxUploadBytes { get; set; } = 50L * 1024 * 1024;
}
