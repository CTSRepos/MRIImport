using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MRIImport.Core.Common;

namespace MRIImport.Core.Files;

/// <summary>Keeps a copy of every uploaded file for audit.</summary>
public interface IImportFileStore
{
    /// <summary>Saves the stream and returns the full path of the saved file.</summary>
    Task<string> SaveAsync(Stream content, string originalFileName, CancellationToken cancellationToken = default);
}

/// <summary>
/// Saves uploaded files to <see cref="ImportOptions.FileSavePath"/> (typically a UNC share).
/// A timestamp is appended to avoid collisions:
/// <c>originalname.xlsx</c> becomes <c>originalname_20240115_143022.xlsx</c>.
/// </summary>
public sealed partial class ImportFileStore(IOptions<ImportOptions> options, ILogger<ImportFileStore> logger) : IImportFileStore
{
    public async Task<string> SaveAsync(Stream content, string originalFileName, CancellationToken cancellationToken = default)
    {
        var folder = options.Value.FileSavePath.TrimEnd('\\', '/');
        var ext = Path.GetExtension(originalFileName);
        var baseName = Path.GetFileNameWithoutExtension(originalFileName);
        var stamp = DateTime.UtcNow.ToString("yyyyMMdd_HHmmss", System.Globalization.CultureInfo.InvariantCulture);
        var fullPath = Path.Combine(folder, $"{baseName}_{stamp}{ext}");

        LogSaving(originalFileName, fullPath);
        try
        {
            Directory.CreateDirectory(folder);
            await using var dest = new FileStream(fullPath, FileMode.Create, FileAccess.Write);
            await content.CopyToAsync(dest, cancellationToken);
        }
        catch (IOException ex)
        {
            LogSaveFailed(ex, originalFileName, fullPath);
            throw;
        }

        return fullPath;
    }

    [LoggerMessage(LogLevel.Information, "Saving uploaded file {OriginalFileName} to {FullPath}")]
    private partial void LogSaving(string originalFileName, string fullPath);

    [LoggerMessage(LogLevel.Error, "Failed to save file {OriginalFileName} to {FullPath}")]
    private partial void LogSaveFailed(Exception ex, string originalFileName, string fullPath);
}
