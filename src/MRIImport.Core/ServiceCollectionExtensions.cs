using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MRIImport.Core.Common;
using MRIImport.Core.Data;
using MRIImport.Core.Files;
using MRIImport.Core.Handlers;

namespace MRIImport.Core;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers the import pipeline: options, file reader/store, database factory and every handler.
    /// To add an import type, register its handler here and add a page that injects it.
    /// </summary>
    public static IServiceCollection AddMriImportCore(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<ImportOptions>()
            .Bind(configuration.GetSection(ImportOptions.SectionName))
            .Validate(o => !string.IsNullOrWhiteSpace(o.FileSavePath),
                $"{ImportOptions.SectionName}:{nameof(ImportOptions.FileSavePath)} is not configured.")
            .ValidateOnStart();

        services.AddSingleton<ImportFileReader>();
        services.AddSingleton<IImportFileStore, ImportFileStore>();
        services.AddSingleton<IMriDbFactory, MriDbFactory>();
        services.AddSingleton<ConnectionStringResolver>();

        services.AddTransient<JournalHandler>();
        services.AddTransient<BudgetHandler>();
        services.AddTransient<CmMiscHandler>();
        services.AddTransient<CmReccHandler>();

        return services;
    }
}
