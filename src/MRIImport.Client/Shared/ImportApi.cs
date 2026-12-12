using System.Net.Http.Json;
using Microsoft.AspNetCore.Components.Forms;

namespace MRIImport.Shared;

/// <summary>
/// The browser's side of the import API. Each call is an ordinary HTTP request, so any server
/// behind the load balancer can answer it.
/// </summary>
public sealed class ImportApi(HttpClient http)
{
    /// <summary>Default upload limit until the server reports its own.</summary>
    public const long DefaultMaxUploadBytes = 50L * 1024 * 1024;

    public async Task<ServerInfo?> GetServerInfoAsync(CancellationToken ct = default)
    {
        try
        {
            return await http.GetFromJsonAsync("api/info", ApiJson.Default.ServerInfo, ct);
        }
        catch (HttpRequestException)
        {
            return null; // the footer just shows less
        }
    }

    /// <summary>
    /// Uploads the file to <c>api/imports/{import}</c> with the page's extra values and returns the result.
    /// Network and server failures come back as a failed result rather than an exception.
    /// </summary>
    public async Task<ImportResult> RunAsync(string import, IBrowserFile file, long maxBytes, string? db, string? userId,
                                             IReadOnlyDictionary<string, string>? values, CancellationToken ct)
    {
        try
        {
            using var form = new MultipartFormDataContent();

            var fileContent = new StreamContent(file.OpenReadStream(maxBytes, ct));
            fileContent.Headers.ContentType = new(string.IsNullOrEmpty(file.ContentType) ? "application/octet-stream" : file.ContentType);
            form.Add(fileContent, "file", file.Name);
            form.Add(new StringContent(db ?? string.Empty), "db");
            form.Add(new StringContent(userId ?? string.Empty), "userId");
            foreach (var (name, value) in values ?? new Dictionary<string, string>())
                form.Add(new StringContent(value), name);

            using var response = await http.PostAsync(new Uri($"api/imports/{import}", UriKind.Relative), form, ct);
            if (response.IsSuccessStatusCode)
            {
                return await response.Content.ReadFromJsonAsync(ApiJson.Default.ImportResult, ct)
                    ?? ImportResult.Failed("The server returned an empty response.");
            }

            var body = await response.Content.ReadAsStringAsync(ct);
            return ImportResult.Failed(
                $"The server could not process the import ({(int)response.StatusCode} {response.ReasonPhrase}).",
                body.Length > 2000 ? body[..2000] : body);
        }
        catch (HttpRequestException ex)
        {
            return ImportResult.Failed("Could not reach the server. Check your connection and try again.", ex.Message);
        }
    }
}
