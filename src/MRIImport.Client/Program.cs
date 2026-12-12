using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using MRIImport.Shared;
using MudBlazor.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);

builder.Services.AddMudServices();

// Calls to the server's import API. The base address follows <base href>, so it also works
// when IIS hosts the app in a sub-application such as /MRIImport/.
builder.Services.AddScoped(_ => new HttpClient
{
    BaseAddress = new Uri(builder.HostEnvironment.BaseAddress),
    Timeout = TimeSpan.FromMinutes(30), // large imports can take a while
});
builder.Services.AddScoped<ImportApi>();

await builder.Build().RunAsync();
