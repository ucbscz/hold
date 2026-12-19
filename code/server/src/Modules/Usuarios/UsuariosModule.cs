using FluentValidation;
using UCB_Hold.Server.Modules.Auditoria.Application;
using UCB_Hold.Server.Modules.Notificaciones.Application;
using UCB_Hold.Server.Modules.Usuarios.Api;
using UCB_Hold.Server.Modules.Usuarios.Application;
using UCB_Hold.Server.Modules.Usuarios.Domain;
using UCB_Hold.Server.Modules.Usuarios.Infrastructure;
using UCB_Hold.Server.Shared.Configuration;
using UCB_Hold.Server.Shared.Kernel;
using UCB_Hold.Server.Shared.Persistence;

namespace UCB_Hold.Server.Modules.Usuarios;

public static class UsuariosModule
{
    public static IServiceCollection AddUsuariosModule(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        var jwtSection = configuration.GetSection(ConfigurationKeys.Jwt);
        services.Configure<JwtSettings>(jwtSection);
        services.AddSingleton<JwtService>();
        services.AddSingleton<AuthCookieService>();
        services.AddPlatformAuthentication(configuration, jwtSection.Get<JwtSettings>()!);

        AddRepositories(services);
        AddServices(services);
        return services;
    }

    private static void AddRepositories(IServiceCollection services)
    {
        services.AddScoped<UsuarioRepository>();
        services.AddScoped<UsuarioReadRepository>();
        services.AddScoped<IUsuarioRepository>(sp => sp.GetRequiredService<UsuarioRepository>());
        services.AddScoped<IUsuarioBloqueo>(sp => sp.GetRequiredService<UsuarioRepository>());
        services.AddScoped<IUsuarioConsultas>(sp => sp.GetRequiredService<UsuarioReadRepository>());
        services.AddScoped<IAuditActorDirectory>(sp => sp.GetRequiredService<UsuarioReadRepository>());
        services.AddScoped<IDestinatariosAdministradores>(sp => sp.GetRequiredService<UsuarioReadRepository>());
        services.AddScoped<IUsuariosHabilitados, UsuariosHabilitadosRepository>();
        services.AddScoped<IUsuarioUnicidadRepository, UsuarioUnicidadRepository>();
        services.AddScoped<IUsuarioSesionRepository, UsuarioSesionRepository>();
        services.AddScoped<IUsuarioCuentaRepository, UsuarioCuentaRepository>();
        services.AddScoped<ICodigoAutenticacionRepository, CodigoAutenticacionRepository>();
        services.AddScoped<ICarreraConsultas, CarreraReadRepository>();
        services.AddScoped<IAuditEntityNames, UsuariosAuditNames>();
        services.AddCrud<Carrera, CarreraDto>();
    }

    private static void AddServices(IServiceCollection services)
    {
        services.AddScoped<UsuarioService>();
        services.AddScoped<UsuarioConsultaService>();
        services.AddScoped<UsuarioEdicion>();
        services.AddScoped<UsuarioRegistroService>();
        services.AddScoped<UsuarioRegistroSolicitud>();
        services.AddScoped<UsuarioUnicidad>();
        services.AddScoped<UsuarioCarreras>();
        services.AddSingleton<ProfileDocumentProtector>();
        services.AddScoped<SesionService>();
        services.AddScoped<BloqueoUsuarioService>();
        services.AddScoped<EmailDeliveryService>();
        services.AddScoped<VerificacionCorreoService>();
        services.AddScoped<RecuperacionContrasenaService>();
        services.AddScoped<CodigoExternoService>();
        services.AddScoped<AutenticacionExternaService>();
        services.AddSingleton<ExternalAuthRedirects>();

        services.AddMapper<Usuario, UsuarioDto, UsuarioMapper>();
        services.AddMapper<Carrera, CarreraDto, CarreraMapper>();
        services.AddScoped<IValidator<UsuarioDto>, UsuarioValidator>();
        services.AddScoped<IValidator<CarreraDto>, CarreraValidator>();
    }
}
