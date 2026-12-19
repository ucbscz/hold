using FluentValidation;
using UCB_Hold.Server.Modules.Mantenimientos.Application;
using UCB_Hold.Server.Modules.Inventario.Application;
using UCB_Hold.Server.Modules.Usuarios.Application;
using UCB_Hold.Server.Modules.Auditoria.Application;
using UCB_Hold.Server.Modules.Prestamos.Application;
using UCB_Hold.Server.Modules.Prestamos.Domain;
using UCB_Hold.Server.Modules.Prestamos.Infrastructure;
using UCB_Hold.Server.Shared.Kernel;

namespace UCB_Hold.Server.Modules.Prestamos;

public static class PrestamosModule
{
    public static IServiceCollection AddPrestamosModule(this IServiceCollection services)
    {
        AddPorts(services);
        AddRepositories(services);
        AddServices(services);
        services.AddMapper<Prestamo, PrestamoDto, PrestamoMapper>();
        services.AddMapper<Contrato, ContratoDto, ContratoMapper>();
        services.AddScoped<IValidator<PrestamoDto>, PrestamoValidator>();
        services.AddScoped<IValidator<ContratoDto>, ContratoValidator>();
        return services;
    }

    private static void AddPorts(IServiceCollection services)
    {
        services.AddScoped<IAuditEntityNames, PrestamosAuditNames>();
        services.AddScoped<IUsuarioEliminacion, PrestamosDeUsuarioEliminado>();
        services.AddScoped<IHistorialPrestamosEquipo, HistorialPrestamosEquipo>();
        services.AddScoped<IOcupacionPorPrestamos, OcupacionPorPrestamos>();
    }

    private static void AddRepositories(IServiceCollection services)
    {
        services.AddScoped<PrestamoReadRepository>();
        services.AddScoped<IPrestamoConsultas>(sp => sp.GetRequiredService<PrestamoReadRepository>());
        services.AddScoped<IPrestamoRepository, PrestamoRepository>();
        services.AddScoped<IReservaPrestamoRepository, ReservaPrestamoRepository>();
        services.AddScoped<IPrestamoEstadoRepository, PrestamoEstadoRepository>();
        services.AddScoped<IDisponibilidadEquipos, PrestamoDisponibilidadRepository>();
        services.AddScoped<IContratoRepository, ContratoRepository>();
        services.AddScoped<ICarritoRepository, CarritoRepository>();
        services.AddScoped<IAvisoDisponibilidadRepository, AvisoDisponibilidadRepository>();
    }

    private static void AddServices(IServiceCollection services)
    {
        services.AddSingleton<ContractHtmlProcessor>();
        services.AddSingleton<HorarioReserva>();
        services.AddScoped<FirmaInstitucional>();
        services.AddScoped<NombresUsuario>();
        services.AddScoped<ElegibilidadReserva>();
        services.AddScoped<ReservaPrestamo>();
        services.AddScoped<RegistroReserva>();
        services.AddScoped<SolicitudReserva>();
        services.AddScoped<PrestamoService>();
        services.AddScoped<PrestamoConsultaService>();
        services.AddScoped<RegistroTransicion>();
        services.AddScoped<TrasTransicionPrestamo>();
        services.AddScoped<CambioEstadoPrestamoService>();
        services.AddScoped<RetornoEquiposService>();
        services.AddScoped<NotificacionPrestamoService>();
        services.AddScoped<ContratoService>();
        services.AddScoped<ContratoConsultaService>();
        services.AddScoped<AvisoDisponibilidadService>();
        services.AddScoped<DisponibilidadCalendario>();
        services.AddScoped<CarritoService>();
        services.AddScoped<PrestamosAtrasados>();
        services.AddScoped<PrestamosVencidos>();
        services.AddScoped<RecordatoriosDevolucion>();
        services.AddScoped<EstadoPrestamoService>();
    }
}
