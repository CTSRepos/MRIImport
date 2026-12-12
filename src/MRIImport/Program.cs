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

    builder.Services.AddRazorComponents()
        .AddInteractiveServerComponents();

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
    builder.Services.AddSingleton<Database>();

    // One line per import (each lives in its own folder under Imports/).
    builder.Services.AddTransient<JournalImport>();
    builder.Services.AddTransient<BudgetImport>();
    builder.Services.AddTransient<TenantChargesImport>();
    builder.Services.AddTransient<RecurringChargesImport>();

    var app = builder.Build();

    if (!app.Environment.IsDevelopment())
    {
        app.UseExceptionHandler("/error", createScopeForErrors: true);
        app.UseHsts();
    }

    app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
    app.UseHttpsRedirection();
    app.UseSerilogRequestLogging();
    app.UseAntiforgery();

    app.MapStaticAssets();
    app.MapRazorComponents<App>()
        .AddInteractiveServerRenderMode();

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
