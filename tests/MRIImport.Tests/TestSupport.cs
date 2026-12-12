using System.Globalization;
using System.Runtime.CompilerServices;

namespace MRIImport.Tests;

internal static class TestSupport
{
    /// <summary>
    /// Validation parses dates and numbers with the current culture (as MRI does, with US settings),
    /// so the tests run in en-US.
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
