using MRIImport.Components;
using MRIImport.Imports.Budget;
using MRIImport.Imports.Journal;
using MRIImport.Imports.RecurringCharges;
using MRIImport.Imports.TenantCharges;
using MRIImport.Shared;
using MudBlazor.Services;
using Serilog;

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console(formatProvider: System.Globalization.CultureInfo.InvariantCulture)
    .CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    builder.Services.AddSerilog((services, cfg) => cfg
        .ReadFrom.Configuration(builder.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext());

    // The pages run in the browser (WebAssembly, project MRIImport.Client) and call the
    // import API below over plain HTTP. Nothing is kept per user on the server, so behind
    // a load balancer any request can go to WEB1 or WEB2, and no WebSockets are needed.
    builder.Services.AddRazorComponents()
        .AddInteractiveWebAssemblyComponents();

    builder.Services.AddMudServices();

    // The app runs inside an MRI iframe. Antiforgery would otherwise add
    // "X-Frame-Options: SAMEORIGIN" and the browser would refuse to show the page.
    builder.Services.AddAntiforgery(o => o.SuppressXFrameOptionsHeader = true);

    // Shared services.
    builder.Services.AddOptions<UploadOptions>()
        .Bind(builder.Configuration.GetSection(UploadOptions.SectionName))
        .Validate(o => !string.IsNullOrWhiteSpace(o.FileSavePath), "ApplicationSettings:FileSavePath is not configured.")
        .ValidateOnStart();
    builder.Services.AddSingleton<UploadStore>();

    // Let uploads up to MaxUploadBytes through (IIS and ASP.NET Core default to about 30 MB).
    var maxRequestBytes = builder.Configuration.GetValue($"{UploadOptions.SectionName}:MaxUploadBytes", 50L * 1024 * 1024) + 1024 * 1024;
    builder.Services.Configure<IISServerOptions>(o => o.MaxRequestBodySize = maxRequestBytes);
    builder.WebHost.ConfigureKestrel(o => o.Limits.MaxRequestBodySize = maxRequestBytes);
    builder.Services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(o => o.MultipartBodyLengthLimit = maxRequestBytes);
    builder.Services.AddSingleton<Database>();

    // One line per import (each lives in its own folder under Imports/; the API in Shared/ImportEndpoints.cs runs them).
    builder.Services.AddTransient<JournalImport>();
    builder.Services.AddTransient<BudgetImport>();
    builder.Services.AddTransient<TenantChargesImport>();
    builder.Services.AddTransient<RecurringChargesImport>();

    var app = builder.Build();

    if (app.Environment.IsDevelopment())
    {
        // Lets Visual Studio set breakpoints in the browser code (uses BlazorDebugProxy; never on IIS).
        app.UseWebAssemblyDebugging();
    }
    else
    {
        app.UseExceptionHandler("/error", createScopeForErrors: true);
        app.UseHsts();
    }

    app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
    app.UseHttpsRedirection();
    app.UseSerilogRequestLogging();
    app.UseAntiforgery();

    app.MapStaticAssets();
    app.MapImportApi();
    app.MapRazorComponents<App>()
        .AddInteractiveWebAssemblyRenderMode()
        .AddAdditionalAssemblies(typeof(MRIImport.Layout.MainLayout).Assembly);

    await app.RunAsync();
}
catch (Exception ex) when (ex is not HostAbortedException)
{
    Log.Fatal(ex, "MRIImport terminated unexpectedly");
}
finally
{
    await Log.CloseAndFlushAsync();
}
