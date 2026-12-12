using System.Text.Json;
using MRIImport.Shared;

namespace MRIImport.Tests;

/// <summary>The server writes results with ASP.NET Core's default JSON; the browser reads them with <see cref="ApiJson"/>.</summary>
public class ApiJsonTests
{
    private static readonly JsonSerializerOptions s_server = new(JsonSerializerDefaults.Web);

    [Fact]
    public void Import_result_round_trips_from_server_json_to_the_browser()
    {
        var sent = ImportResult.Invalid([new ImportError(3, "Entity '00009' is invalid."), new ImportError(0, "REF '1' is out of balance.")]);

        var json = JsonSerializer.Serialize(sent, s_server);
        var received = JsonSerializer.Deserialize(json, ApiJson.Default.ImportResult);

        Assert.NotNull(received);
        Assert.False(received.Success);
        Assert.Equal(sent.Message, received.Message);
        Assert.Equal(sent.Errors, received.Errors);
    }

    [Fact]
    public void Failed_result_keeps_technical_detail()
    {
        var json = JsonSerializer.Serialize(ImportResult.Failed("Database error.", "SqlException: timeout"), s_server);

        var received = JsonSerializer.Deserialize(json, ApiJson.Default.ImportResult);

        Assert.Equal("SqlException: timeout", received?.TechnicalDetail);
    }
}
