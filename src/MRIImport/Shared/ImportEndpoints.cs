using System.Data.Common;
using System.Globalization;
using System.Reflection;
using Microsoft.Extensions.Options;
using MRIImport.Imports.Budget;
using MRIImport.Imports.Journal;
using MRIImport.Imports.RecurringCharges;
using MRIImport.Imports.TenantCharges;

namespace MRIImport.Shared;

/// <summary>
/// The HTTP API the browser calls. Every request stands alone (nothing is kept between
/// requests), so WEB1 and WEB2 can each answer any of them: no sticky sessions or WebSockets.
/// <list type="bullet">
///   <item><c>GET  api/info</c>: server name, build and upload limit for the page footer.</item>
///   <item><c>POST api/imports/{name}</c>: multipart form with <c>file</c>, <c>db</c>, <c>userId</c>
///         and the page's extra fields; saves the upload, runs the import, returns an <see cref="ImportResult"/>.</item>
/// </list>
/// </summary>
public static partial class ImportEndpoints
{
    private static readonly string s_serverName = System.Net.Dns.GetHostName();
    private static readonly string s_build = BuildInfo();

    public static void MapImportApi(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/info", (IOptions<UploadOptions> options) =>
            new ServerInfo(s_serverName, s_build, options.Value.MaxUploadBytes));

        // No antiforgery token: the API uses no cookies or sign-in, so there is no session to forge.
        app.MapPost("/api/imports/{name}", RunImportAsync).DisableAntiforgery();
    }

    private static async Task<IResult> RunImportAsync(
        string name, HttpRequest http, IServiceProvider services, UploadStore uploads,
        IOptions<UploadOptions> options, ILoggerFactory loggers, CancellationToken ct)
    {
        var logger = loggers.CreateLogger(typeof(ImportEndpoints));
        var form = await http.ReadFormAsync(ct);
        var db = form["db"].ToString();
        var userId = form["userId"].ToString();

        if (form.Files.GetFile("file") is not { } file)
            return Results.Ok(ImportResult.Failed("No file was uploaded."));

        if (file.Length > options.Value.MaxUploadBytes)
            return Results.Ok(ImportResult.Failed($"'{file.FileName}' is larger than the {options.Value.MaxUploadBytes / (1024 * 1024)} MB limit."));

        LogStarted(logger, name, file.FileName, userId, db);
        try
        {
            string savedPath;
            await using (var stream = file.OpenReadStream())
            {
                savedPath = await uploads.SaveAsync(stream, file.FileName, ct);
            }

            var request = new ImportRequest(savedPath, file.FileName, db, userId);

            // One line per import (each lives in its own folder under Imports/).
            Task<ImportResult>? run = name.ToLowerInvariant() switch
            {
                "journal" => services.GetRequiredService<JournalImport>().RunAsync(request),
                "budget" => services.GetRequiredService<BudgetImport>().RunAsync(request, form["updateExisting"] == "true"),
                "cmmisc" => RunTenantCharges(services, request, form),
                "cmrecc" => services.GetRequiredService<RecurringChargesImport>().RunAsync(request),
                _ => null,
            };
            if (run is null)
                return Results.NotFound();

            var result = await run;
            LogFinished(logger, name, result.Success, result.Message, result.Errors.Count);
            return Results.Ok(result);
        }
        catch (ImportFileException ex)
        {
            return Results.Ok(ImportResult.Failed(ex.Message));
        }
        catch (DbException ex)
        {
            // Every import writes in one transaction, so a database error means nothing was saved.
            LogDatabaseError(logger, ex, name);
            return Results.Ok(ImportResult.Failed("The import failed with a database error. Nothing was saved.", ex.Message));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LogUnexpectedError(logger, ex, name);
            return Results.Ok(ImportResult.Failed("An unexpected error occurred during the import.", ex.ToString()));
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "{Import}: {File} by {UserId} into {Db}")]
    private static partial void LogStarted(ILogger logger, string import, string file, string userId, string db);

    [LoggerMessage(Level = LogLevel.Information, Message = "{Import}: success = {Success}. {Message} ({Errors} validation errors)")]
    private static partial void LogFinished(ILogger logger, string import, bool success, string message, int errors);

    [LoggerMessage(Level = LogLevel.Error, Message = "{Import}: database error")]
    private static partial void LogDatabaseError(ILogger logger, Exception ex, string import);

    [LoggerMessage(Level = LogLevel.Error, Message = "{Import}: unexpected error")]
    private static partial void LogUnexpectedError(ILogger logger, Exception ex, string import);

    /// <summary>Tenant charges also need the batch description and date the user typed on the page.</summary>
    private static Task<ImportResult> RunTenantCharges(IServiceProvider services, ImportRequest request, IFormCollection form)
    {
        var description = form["batchDescription"].ToString().Trim();
        if (description.Length == 0)
            throw new ImportFileException("Enter a batch description.");

        if (!DateTime.TryParseExact(form["batchDate"].ToString(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var batchDate))
            throw new ImportFileException("Enter a valid batch date.");

        return services.GetRequiredService<TenantChargesImport>().RunAsync(request, batchDate, description);
    }

    /// <summary>Which build is running: the git commit (added by the SDK) and when the DLL was built.</summary>
    private static string BuildInfo()
    {
        var assembly = typeof(ImportEndpoints).Assembly;
        var version = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "";
        var plus = version.IndexOf('+', StringComparison.Ordinal);
        var commit = plus >= 0 ? version[(plus + 1)..] : "";
        if (commit.Length > 7) commit = commit[..7];
        var built = File.GetLastWriteTime(assembly.Location).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
        return commit.Length > 0 ? $"{commit} ({built})" : built;
    }
}
