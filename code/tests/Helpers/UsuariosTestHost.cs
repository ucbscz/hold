using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using UCB_Hold.Server.Modules.Auditoria;
using UCB_Hold.Server.Modules.Notificaciones;
using UCB_Hold.Server.Modules.Prestamos.Infrastructure;
using UCB_Hold.Server.Modules.Usuarios;
using UCB_Hold.Server.Modules.Usuarios.Application;
using UCB_Hold.Server.Shared.Caching;
using UCB_Hold.Server.Shared.Configuration;
using UCB_Hold.Server.Shared.Email;
using UCB_Hold.Server.Shared.Persistence;
using UCB_Hold.Server.Shared.Security;

namespace UCB_Hold.Tests.Helpers;

internal static class UsuariosTestHost
{
    public const string FrontendUrl = "https://app.test";

    public static readonly JwtSettings Jwt = new()
    {
        Key = "test_key_at_least_32_chars_long!!",
        Issuer = "TestIssuer",
        Audience = "TestAudience",
        ExpiresInMinutes = 60,
        RefreshTokenExpiryDays = 7,
    };

    public static IServiceProvider Build(
        ApplicationDbContext db,
        IEmailSender? email = null,
        IDistributedCache? cache = null
    )
    {
        var services = new ServiceCollection();
        services.AddSingleton(db);
        services.AddSingleton<ILoggerFactory>(NullLoggerFactory.Instance);
        services.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));
        services.AddSingleton<IHttpContextAccessor, HttpContextAccessor>();
        services.AddSingleton(Environment());
        services.AddSingleton(email ?? new DisabledEmailSender());
        services.AddSingleton(Options.Create(TestBranding.Settings));
        services.AddSingleton(new CacheRepository(cache ?? MemoryCache(), NullLogger<CacheRepository>.Instance));
        services.AddSingleton(DataProtector());
        services.AddScoped<IUsuarioEliminacion>(_ => new PrestamosDeUsuarioEliminado(db));
        services.AddAuditoriaModule();
        services.AddNotificacionesModule();
        services.AddUsuariosModule(Configuration());
        return services.BuildServiceProvider().CreateScope().ServiceProvider;
    }

    private static IConfiguration Configuration() =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Key"] = Jwt.Key,
                ["Jwt:Issuer"] = Jwt.Issuer,
                ["Jwt:Audience"] = Jwt.Audience,
                ["Jwt:ExpiresInMinutes"] = "60",
                ["Jwt:RefreshTokenExpiryDays"] = "7",
                ["Authentication:InstitutionalDomain"] = "ucb.edu.bo",
                ["Authentication:FrontendUrl"] = FrontendUrl + "/",
            })
            .Build();

    private static IWebHostEnvironment Environment()
    {
        var environment = new Mock<IWebHostEnvironment>();
        environment.SetupGet(item => item.EnvironmentName).Returns(Environments.Development);
        return environment.Object;
    }

    private static MemoryDistributedCache MemoryCache() =>
        new(Options.Create(new MemoryDistributedCacheOptions()));

    private static SensitiveDataProtector DataProtector() =>
        new(
            new EphemeralDataProtectionProvider(),
            TestBranding.DataProtectionOptions,
            NullLogger<SensitiveDataProtector>.Instance
        );
}
