using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using UCB_Hold.Server.Modules.Auditoria;
using UCB_Hold.Server.Modules.Auditoria.Application;
using UCB_Hold.Server.Modules.Inventario;
using UCB_Hold.Server.Modules.Inventario.Application;
using UCB_Hold.Server.Modules.Mantenimientos;
using UCB_Hold.Server.Modules.Mantenimientos.Application;
using UCB_Hold.Server.Modules.Prestamos.Infrastructure;
using UCB_Hold.Server.Modules.Usuarios.Application;
using UCB_Hold.Server.Modules.Usuarios.Infrastructure;
using UCB_Hold.Server.Shared.Caching;
using UCB_Hold.Server.Shared.Configuration;
using UCB_Hold.Server.Shared.Persistence;
using UCB_Hold.Server.Shared.Search;

namespace UCB_Hold.Tests.Helpers;

internal static class InventarioTestHost
{
    public static IServiceProvider Build(ApplicationDbContext db, Action<IServiceCollection>? configure = null)
    {
        var services = new ServiceCollection();
        services.AddSingleton(db);
        services.AddSingleton<ILoggerFactory>(NullLoggerFactory.Instance);
        services.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));
        services.AddSingleton<IHttpContextAccessor, HttpContextAccessor>();
        services.AddSingleton(Options.Create(TestBranding.Settings));
        services.AddSingleton(TestBranding.Clock);
        services.AddSingleton<IDistributedCache>(new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions())));
        services.AddSingleton<CacheRepository>();
        services.AddSingleton(typeof(ISearchIndex<>), typeof(NullSearchIndex<>));
        AddLowerModulePorts(services);
        services.AddAuditoriaModule();
        services.AddInventarioModule(new ConfigurationBuilder().Build());
        services.AddMantenimientosModule();
        configure?.Invoke(services);
        var options = new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true };
        return services.BuildServiceProvider(options).CreateScope().ServiceProvider;
    }

    private static void AddLowerModulePorts(IServiceCollection services)
    {
        services.AddScoped<UsuarioReadRepository>();
        services.AddScoped<IAuditActorDirectory>(sp => sp.GetRequiredService<UsuarioReadRepository>());
        services.AddScoped<IUsuarioConsultas>(sp => sp.GetRequiredService<UsuarioReadRepository>());
        services.AddScoped<ICarreraConsultas, CarreraReadRepository>();
        services.AddScoped<IHistorialPrestamosEquipo, HistorialPrestamosEquipo>();
        services.AddScoped<IOcupacionPorPrestamos, OcupacionPorPrestamos>();
    }
}
