using MRIImport.Core.Common;

namespace MRIImport.Core.Abstractions;

/// <summary>
/// The extensibility contract for an import type (Journal, Budget, CMMisc, ...).
/// Most handlers derive from <see cref="Handlers.ImportHandlerBase{TRow, TReference}"/>
/// rather than implementing this interface directly.
/// </summary>
public interface IImportHandler
{
    /// <summary>Display name shown as the page title.</summary>
    string ImportName { get; }

    /// <summary>
    /// File name of the Excel template under <c>wwwroot/templates</c>, or null if there is none.
    /// </summary>
    string? TemplateFileName { get; }

    /// <summary>Help text shown in the info dialog. Each entry is a paragraph.</summary>
    IReadOnlyList<string> InfoText { get; }

    /// <summary>
    /// Parses, validates and uploads the saved import file.
    /// Never throws for expected failures; those are reported through <see cref="ImportResult"/>.
    /// </summary>
    Task<ImportResult> ExecuteAsync(ImportContext context, CancellationToken cancellationToken = default);
}
