using FluentValidation;
using Microsoft.EntityFrameworkCore;
using UCB_Hold.Server.Modules.Configuracion.Application;
using UCB_Hold.Server.Modules.Configuracion.Domain;
using UCB_Hold.Server.Modules.Prestamos.Domain;
using UCB_Hold.Server.Shared.Persistence;

namespace UCB_Hold.Server.Modules.Prestamos.Application;

public class PrestamoValidator : AbstractValidator<PrestamoDto>
{
    private readonly HorarioReserva _horario;

    public PrestamoValidator(
        ApplicationDbContext dbContext,
        HorarioReserva horario,
        IConfiguracionProvider configRepository
    )
    {
        _horario = horario;
        AddDestinoRules();
        AddUsuarioRules(dbContext);
        AddEquipoRules();
        AddFechaRules();
        AddHorarioRules(configRepository);
    }

    private void AddDestinoRules()
    {
        RuleFor(p => p.DestinoPrestamo).Must(DestinoUso.EsValido)
            .WithMessage("Selecciona uso interno o externo");
        RuleFor(p => p).Must(p => p.DestinoPrestamo == DestinoUso.Casa
            || !p.FechaPrestamoEsperada.HasValue || !p.FechaDevolucionEsperada.HasValue
            || _horario.MismoDia(p.FechaPrestamoEsperada.Value, p.FechaDevolucionEsperada.Value))
            .WithMessage("El uso interno en clases o laboratorio requiere devolución el mismo día");
    }

    private void AddUsuarioRules(ApplicationDbContext dbContext) =>
        RuleFor(p => p.CarnetUsuario)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage("Carnet de usuario requerido")
            .MustAsync(
                async (carnet, cancellationToken) =>
                    await dbContext.Usuarios.AnyAsync(
                        u => u.Carnet == carnet && !u.EstadoEliminado,
                        cancellationToken
                    )
            )
            .WithMessage("Usuario no existe o está inactivo");

    private void AddEquipoRules()
    {
        RuleFor(p => p.GrupoEquipoId)
            .NotEmpty()
            .WithMessage("Debe seleccionar al menos un equipo")
            .Must(groups => groups == null || groups.Count <= 100)
            .WithMessage("No se pueden reservar más de 100 unidades por solicitud");

        RuleForEach(p => p.GrupoEquipoId)
            .GreaterThan(0)
            .WithMessage("El identificador del equipo no es válido");

        RuleFor(p => p.Contrato)
            .MaximumLength(ContractHtmlProcessor.MaxHtmlLength)
            .WithMessage("El contrato supera el tamaño máximo permitido");
    }

    private void AddFechaRules()
    {
        RuleFor(p => p.FechaPrestamoEsperada)
            .NotNull()
            .WithMessage("Fecha préstamo esperada requerida")
            .Must(date => !date.HasValue || date.Value >= DateTime.UtcNow)
            .WithMessage("La fecha y hora de inicio no puede estar en el pasado")
            .Must(date => !date.HasValue || date.Value <= DateTime.UtcNow.AddYears(1))
            .WithMessage("La fecha de inicio no puede superar un año desde la fecha actual");

        RuleFor(p => p.FechaDevolucionEsperada)
            .NotNull()
            .WithMessage("Fecha devolución esperada requerida");

        RuleFor(p => p)
            .Must(p =>
                !p.FechaPrestamoEsperada.HasValue
                || !p.FechaDevolucionEsperada.HasValue
                || p.FechaDevolucionEsperada.Value > p.FechaPrestamoEsperada.Value
            )
            .WithMessage("La fecha y hora de devolución debe ser posterior al inicio del préstamo");
    }

    private void AddHorarioRules(IConfiguracionProvider configRepository)
    {
        RuleFor(p => p)
            .MustAsync((p, cancellationToken) => CumpleConfiguracion(
                p,
                configRepository,
                (inicio, fin, config) => fin - inicio >= TimeSpan.FromMinutes(config.TiempoMinimoReservaMinutos),
                cancellationToken
            ))
            .WithMessage(p => "El préstamo no cumple la duración mínima requerida");

        RuleFor(p => p)
            .MustAsync((p, cancellationToken) => CumpleConfiguracion(
                p,
                configRepository,
                _horario.EsValido,
                cancellationToken
            ))
            .WithMessage(_horario.Mensaje);
    }

    private static async Task<bool> CumpleConfiguracion(
        PrestamoDto prestamo,
        IConfiguracionProvider configRepository,
        Func<DateTime, DateTime, ConfiguracionSistema, bool> regla,
        CancellationToken cancellationToken
    )
    {
        if (!prestamo.FechaPrestamoEsperada.HasValue || !prestamo.FechaDevolucionEsperada.HasValue)
            return true;

        var config = await configRepository.GetConfiguracion(cancellationToken);
        return regla(prestamo.FechaPrestamoEsperada.Value, prestamo.FechaDevolucionEsperada.Value, config);
    }
}
