using System.Globalization;
using Microsoft.Extensions.Options;

namespace MRIImport.Shared;

/// <summary>Settings from the <c>ApplicationSettings</c> section of appsettings.json.</summary>
public sealed class UploadOptions
{
    public const string SectionName = "ApplicationSettings";

    /// <summary>Folder (local or UNC) where every uploaded file is kept for audit.</summary>
    public string FileSavePath { get; set; } = string.Empty;

    /// <summary>Largest file accepted, in bytes. Default 50 MB.</summary>
    public long MaxUploadBytes { get; set; } = 50L * 1024 * 1024;
}

/// <summary>
/// Saves each upload to <see cref="UploadOptions.FileSavePath"/> with a timestamp:
/// <c>name.xlsx</c> is saved as <c>name_20240115_143022.xlsx</c>.
/// </summary>
public sealed class UploadStore(IOptions<UploadOptions> options)
{
    public async Task<string> SaveAsync(Stream content, string fileName, CancellationToken cancellationToken)
    {
        var folder = options.Value.FileSavePath.TrimEnd('\\', '/');
        var stamp = DateTime.UtcNow.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture);
        var path = Path.Combine(folder, $"{Path.GetFileNameWithoutExtension(fileName)}_{stamp}{Path.GetExtension(fileName)}");

        Directory.CreateDirectory(folder);
        await using var file = new FileStream(path, FileMode.Create, FileAccess.Write);
        await content.CopyToAsync(file, cancellationToken);
        return path;
    }
}
