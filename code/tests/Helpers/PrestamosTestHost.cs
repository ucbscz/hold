using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using UCB_Hold.Server.Modules.Auditoria;
using UCB_Hold.Server.Modules.Configuracion;
using UCB_Hold.Server.Modules.Inventario;
using UCB_Hold.Server.Modules.Mantenimientos;
using UCB_Hold.Server.Modules.Notificaciones;
using UCB_Hold.Server.Modules.Prestamos;
using UCB_Hold.Server.Modules.Usuarios;
using UCB_Hold.Server.Shared.Caching;
using UCB_Hold.Server.Shared.Email;
using UCB_Hold.Server.Shared.Persistence;
using UCB_Hold.Server.Shared.Search;
using UCB_Hold.Server.Shared.Security;

namespace UCB_Hold.Tests.Helpers;

internal static class PrestamosTestHost
{
    public static SensitiveDataProtector DataProtector() =>
        new(
            new EphemeralDataProtectionProvider(),
            TestBranding.DataProtectionOptions,
            NullLogger<SensitiveDataProtector>.Instance
        );

    public static IServiceProvider Build(
        ApplicationDbContext db,
        CacheRepository cache,
        SensitiveDataProtector sensitiveData
    )
    {
        var services = new ServiceCollection();
        services.AddSingleton(db);
        services.AddSingleton<ILoggerFactory>(NullLoggerFactory.Instance);
        services.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));
        services.AddSingleton<IHttpContextAccessor, HttpContextAccessor>();
        services.AddSingleton(Environment());
        services.AddSingleton<IEmailSender>(new DisabledEmailSender());
        services.AddSingleton(Options.Create(TestBranding.Settings));
        services.AddSingleton(TestBranding.Clock);
        services.AddSingleton(cache);
        services.AddSingleton(sensitiveData);
        services.AddSingleton(typeof(ISearchIndex<>), typeof(NullSearchIndex<>));
        AddModules(services);
        return services.BuildServiceProvider().CreateScope().ServiceProvider;
    }

    private static void AddModules(IServiceCollection services)
    {
        var configuration = Configuration();
        services.AddAuditoriaModule();
        services.AddNotificacionesModule();
        services.AddConfiguracionModule();
        services.AddUsuariosModule(configuration);
        services.AddInventarioModule(configuration);
        services.AddPrestamosModule();
        services.AddMantenimientosModule();
    }

    private static IConfiguration Configuration() =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Key"] = UsuariosTestHost.Jwt.Key,
                ["Jwt:Issuer"] = UsuariosTestHost.Jwt.Issuer,
                ["Jwt:Audience"] = UsuariosTestHost.Jwt.Audience,
                ["Authentication:InstitutionalDomain"] = "ucb.edu.bo",
                ["Authentication:FrontendUrl"] = UsuariosTestHost.FrontendUrl + "/",
            })
            .Build();

    private static IWebHostEnvironment Environment()
    {
        var environment = new Mock<IWebHostEnvironment>();
        environment.SetupGet(item => item.EnvironmentName).Returns(Environments.Development);
        return environment.Object;
    }
}
