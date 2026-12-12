using Microsoft.Extensions.Configuration;

namespace MRIImport.Core.Data;

/// <summary>
/// Maps the <c>db</c> query-string value MRI passes in onto a named connection string.
/// Only databases listed under <c>ConnectionStrings</c> can be reached; an unknown or
/// missing name falls back to <c>DEFAULT</c>.
/// </summary>
public sealed class ConnectionStringResolver(IConfiguration configuration)
{
    public const string DefaultName = "DEFAULT";

    public string Resolve(string? databaseName)
    {
        var named = string.IsNullOrWhiteSpace(databaseName) ? null : configuration.GetConnectionString(databaseName);
        return named
            ?? configuration.GetConnectionString(DefaultName)
            ?? throw new InvalidOperationException(
                $"No connection string found for database '{databaseName}' and no '{DefaultName}' connection string is configured.");
    }
}
