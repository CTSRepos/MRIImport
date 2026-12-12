using Microsoft.Extensions.Logging;

namespace MRIImport.Core.Data;

/// <summary>Creates an <see cref="MriDb"/> for a given MRI database.</summary>
public interface IMriDbFactory
{
    MriDb Create(string connectionString);
}

public sealed class MriDbFactory(ILogger<MriDb> logger) : IMriDbFactory
{
    public MriDb Create(string connectionString) => new(connectionString, logger);
}
