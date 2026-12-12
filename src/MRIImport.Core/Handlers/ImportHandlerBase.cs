using Microsoft.Extensions.Logging;
using MRIImport.Core.Abstractions;
using MRIImport.Core.Common;
using MRIImport.Core.Data;
using MRIImport.Core.Files;
using MRIImport.Core.Models;

namespace MRIImport.Core.Handlers;

/// <summary>
/// The shared import pipeline:
/// check page inputs → parse file → normalise rows → load reference data → validate → upload.
/// A handler supplies the import-specific steps; validation is a pure function of the rows
/// and the reference data so it can be unit-tested without a database.
/// </summary>
/// <typeparam name="TRow">The import row model.</typeparam>
/// <typeparam name="TReference">The reference data the validation needs.</typeparam>
public abstract partial class ImportHandlerBase<TRow, TReference>(
    ImportFileReader reader,
    IMriDbFactory dbFactory,
    ILogger logger) : IImportHandler
    where TRow : MRITableBase, new()
{
    protected const string ValidationFailedMessage = "File not imported due to validation errors.";

    public abstract string ImportName { get; }
    public abstract string? TemplateFileName { get; }
    public abstract IReadOnlyList<string> InfoText { get; }

    /// <summary>Checks import-specific page inputs. Returns an error message, or null if they are fine.</summary>
    protected virtual string? CheckParameters(ImportContext context) => null;

    /// <summary>Cleans up a parsed row (trim, upper-case, ...) before validation.</summary>
    protected internal virtual void Normalize(TRow row) { }

    /// <summary>Loads the lookup lists the validation checks against.</summary>
    protected abstract Task<TReference> LoadReferenceDataAsync(MriDb db, CancellationToken cancellationToken);

    /// <summary>Validates every row. Returns all errors found (empty if the file is valid).</summary>
    protected internal abstract List<ImportError> Validate(IReadOnlyList<TRow> rows, TReference reference);

    /// <summary>Writes the rows to MRI and returns the success message shown to the user.</summary>
    protected abstract Task<string> UploadAsync(MriDb db, List<TRow> rows, ImportContext context);

    public async Task<ImportResult> ExecuteAsync(ImportContext context, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(context);
        LogStarted(ImportName, context.OriginalFileName, context.UserId);

        if (CheckParameters(context) is { } parameterError)
            return ImportResult.Failed(parameterError);

        List<TRow> rows;
        try
        {
            rows = reader.Read<TRow>(context.FilePath);
        }
        catch (ImportFileException ex)
        {
            return ImportResult.Failed(ex.Message);
        }

        if (rows.Count == 0)
            return ImportResult.Failed("The import file contained no data rows.");

        foreach (var row in rows)
            Normalize(row);

        var db = dbFactory.Create(context.ConnectionString);

        TReference reference;
        try
        {
            reference = await LoadReferenceDataAsync(db, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LogReferenceDataFailed(ex, ImportName);
            return ImportResult.Failed("Could not load reference data from the database.", ex.Message);
        }

        var errors = Validate(rows, reference);
        if (errors.Count > 0)
        {
            LogValidationFailed(ImportName, errors.Count);
            return ImportResult.ValidationFailed(ValidationFailedMessage, errors);
        }

        // Writes are deliberately not cancellable: once the transaction starts it either
        // commits or rolls back as a whole, even if the user closes the page.
        try
        {
            var message = await UploadAsync(db, rows, context);
            LogSucceeded(ImportName, message);
            return ImportResult.Succeeded(message);
        }
#pragma warning disable CA1031 // any database failure is reported to the user, not thrown
        catch (Exception ex)
#pragma warning restore CA1031
        {
            LogUploadFailed(ex, ImportName);
            return ImportResult.Failed("Import failed while writing to the database.", ex.Message);
        }
    }

    /// <summary>Formats "1 row" / "2 rows".</summary>
    protected static string Plural(int count, string singular, string plural) =>
        count == 1 ? singular : plural;

    [LoggerMessage(LogLevel.Information, "{Import} started for {File} by {UserId}")]
    private partial void LogStarted(string import, string file, string userId);

    [LoggerMessage(LogLevel.Error, "{Import}: failed to load reference data")]
    private partial void LogReferenceDataFailed(Exception ex, string import);

    [LoggerMessage(LogLevel.Warning, "{Import}: validation failed with {Count} errors")]
    private partial void LogValidationFailed(string import, int count);

    [LoggerMessage(LogLevel.Information, "{Import} succeeded: {Message}")]
    private partial void LogSucceeded(string import, string message);

    [LoggerMessage(LogLevel.Error, "{Import}: upload failed")]
    private partial void LogUploadFailed(Exception ex, string import);
}
