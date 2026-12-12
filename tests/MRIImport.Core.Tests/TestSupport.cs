using System.Globalization;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.Logging.Abstractions;
using MRIImport.Core.Data;
using MRIImport.Core.Files;

namespace MRIImport.Core.Tests;

internal static class TestSupport
{
    /// <summary>
    /// Validation parses dates and numbers with the current culture (as the original app did),
    /// and MRI runs with US settings, so the tests do too.
    /// </summary>
    [ModuleInitializer]
    internal static void UseUsCulture()
    {
        var us = CultureInfo.GetCultureInfo("en-US");
        CultureInfo.DefaultThreadCurrentCulture = us;
        CultureInfo.DefaultThreadCurrentUICulture = us;
        CultureInfo.CurrentCulture = us;
        CultureInfo.CurrentUICulture = us;
    }

    public static ImportFileReader Reader { get; } = new(NullLogger<ImportFileReader>.Instance);

    public static IMriDbFactory DbFactory { get; } = new MriDbFactory(NullLogger<MriDb>.Instance);

    /// <summary>A temp file that deletes itself.</summary>
    public sealed class TempFile : IDisposable
    {
        public TempFile(string extension) =>
            Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"mriimport-test-{Guid.NewGuid():N}{extension}");

        public string Path { get; }

        public void Dispose()
        {
            if (File.Exists(Path)) File.Delete(Path);
        }
    }
}
