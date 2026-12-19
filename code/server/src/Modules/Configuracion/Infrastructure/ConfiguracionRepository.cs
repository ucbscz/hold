using Microsoft.EntityFrameworkCore;
using Npgsql;
using UCB_Hold.Server.Modules.Configuracion.Application;
using UCB_Hold.Server.Modules.Configuracion.Domain;
using UCB_Hold.Server.Shared.Caching;
using UCB_Hold.Server.Shared.Persistence;

namespace UCB_Hold.Server.Modules.Configuracion.Infrastructure;

public class ConfiguracionRepository : IConfiguracionRepository
{
    private readonly ApplicationDbContext _dbContext;
    private readonly CacheRepository _cache;
    private const string CacheKey = "ConfiguracionGlobal:v2";
    private const int DefaultConfigurationId = 1;

    public ConfiguracionRepository(ApplicationDbContext dbContext, CacheRepository cache)
    {
        _dbContext = dbContext;
        _cache = cache;
    }

    public async Task<ConfiguracionSistema> GetConfiguracion(
        CancellationToken cancellationToken = default
    )
    {
        var cached = await _cache.Get<ConfiguracionSistema>(CacheKey, cancellationToken);
        if (cached.IsSuccess && cached.Value != null)
        {
            return cached.Value;
        }

        ConfiguracionSistema? config;
        try
        {
            config = await _dbContext.ConfiguracionesSistema.SingleOrDefaultAsync(
                current => current.Id == DefaultConfigurationId,
                cancellationToken
            );
        }
        catch (PostgresException exception)
            when (exception.SqlState == PostgresErrorCodes.UndefinedTable)
        {
            return ConfiguracionSeed.Default;
        }
        if (config == null)
        {
            config = ConfiguracionSeed.Default;
            _dbContext.ConfiguracionesSistema.Add(config);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        await _cache.Set(CacheKey, config, TimeSpan.FromDays(1), cancellationToken);
        return config;
    }

    public async Task Update(
        ConfiguracionSistema config,
        CancellationToken cancellationToken = default
    )
    {
        var existing = await _dbContext.ConfiguracionesSistema.FirstOrDefaultAsync(
            current => current.Id == config.Id,
            cancellationToken
        );

        if (existing == null)
            throw new KeyNotFoundException("No existe una configuración del sistema para actualizar.");

        _dbContext.Entry(existing).CurrentValues.SetValues(config);
        await _dbContext.SaveChangesAsync(cancellationToken);
        await _cache.Remove(CacheKey, cancellationToken);
    }
}
