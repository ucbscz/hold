using UCB_Hold.Server.Modules.Auditoria;
using UCB_Hold.Server.Modules.Configuracion;
using UCB_Hold.Server.Modules.Inventario;
using UCB_Hold.Server.Modules.Mantenimientos;
using UCB_Hold.Server.Modules.Notificaciones;
using UCB_Hold.Server.Modules.Prestamos;
using UCB_Hold.Server.Modules.Usuarios;
using UCB_Hold.Server.Shared.Configuration;
using UCB_Hold.Server.Shared.Security;

namespace UCB_Hold.Server.Bootstrap;

public static class ModuleRegistration
{
    public static IServiceCollection AddPlatformSettings(
        this IServiceCollection services,
        IConfiguration configuration,
        IWebHostEnvironment environment
    )
    {
        services.AddBranding(configuration);
        services.AddRegion(configuration);
        DataProtectionConfiguration.Configure(services, configuration, environment);
        return services.AddSingleton<SensitiveDataProtector>();
    }

    public static IServiceCollection AddModules(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        services.AddAuditoriaModule();
        services.AddNotificacionesModule();
        services.AddConfiguracionModule();
        services.AddUsuariosModule(configuration);
        services.AddInventarioModule(configuration);
        services.AddPrestamosModule();
        return services.AddMantenimientosModule();
    }
}
