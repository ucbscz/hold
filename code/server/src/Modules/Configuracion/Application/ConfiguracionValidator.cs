using System.Globalization;
using FluentValidation;
using UCB_Hold.Server.Shared.Security;

namespace UCB_Hold.Server.Modules.Configuracion.Application;

public class ConfiguracionValidator : AbstractValidator<ConfiguracionDto>
{
    private const int MaxHorarios = 373;
    private const int MinutosPorDia = 1440;
    private const int DuracionMinimaReserva = 30;

    public ConfiguracionValidator()
    {
        ValidarHorarios();
        ValidarHorarioGeneral();
        ValidarResponsable();
        ValidarTiempos();
    }

    private void ValidarHorarios()
    {
        RuleFor(c => c.Horarios).NotNull().Must(HorariosUnicos)
            .WithMessage("No repitas días u horarios y limita las excepciones a un año.");
        RuleForEach(c => c.Horarios).Must(HorarioValido)
            .WithMessage("Cada día abierto debe permitir la duración mínima de reserva configurada.");
    }

    private void ValidarHorarioGeneral()
    {
        RuleFor(c => c.MontoMinimoContrato)
            .GreaterThanOrEqualTo(0).WithMessage("El monto mínimo no puede ser negativo.");

        RuleFor(c => c.HorarioInicioMinutos)
            .GreaterThanOrEqualTo(0).WithMessage("El horario de inicio debe ser válido.")
            .LessThan(c => c.HorarioFinMinutos).WithMessage("El horario de inicio debe ser menor al horario de fin.");

        RuleFor(c => c.HorarioFinMinutos)
            .InclusiveBetween(0, 1439).WithMessage("El horario de fin debe estar entre 00:00 y 23:59.");

        RuleFor(c => c).Must(c => (long)c.HorarioFinMinutos - c.HorarioInicioMinutos >= c.TiempoMinimoReservaMinutos)
            .WithMessage("El horario de atención debe permitir la duración mínima de reserva.");
    }

    private void ValidarResponsable()
    {
        RuleFor(c => c.NombreJefeCarrera)
            .NotEmpty().WithMessage("El nombre del jefe de carrera es obligatorio.")
            .MaximumLength(255).WithMessage("El nombre no puede exceder los 255 caracteres.");

        RuleFor(c => c.FirmaJefeCarreraBase64)
            .NotEmpty().WithMessage("La firma es obligatoria.")
            .Must(firma => AllowedImage.IsValidDataUri(firma, AllowedImage.MaxSignatureBytes))
            .WithMessage("La firma debe ser una imagen PNG, JPG o WebP de hasta 1 MB.");

        RuleFor(c => c.CarnetJefeCarrera).MaximumLength(20);
    }

    private void ValidarTiempos()
    {
        RuleFor(c => c.TiempoMinimoReservaMinutos)
            .GreaterThanOrEqualTo(DuracionMinimaReserva).WithMessage("La duración mínima debe ser de al menos 30 minutos.");

        RuleFor(c => c.TiempoRecordatorioPrevioMinutos)
            .GreaterThanOrEqualTo(0).WithMessage("El tiempo de recordatorio no puede ser negativo.");

        RuleFor(c => c.MinutosGraciaAtraso)
            .GreaterThanOrEqualTo(0).WithMessage("Los minutos de gracia no pueden ser negativos.");
    }

    private static bool HorariosUnicos(List<HorarioAtencionDto>? horarios) =>
        horarios != null
        && horarios.Count <= MaxHorarios
        && horarios.All(horario => horario != null)
        && horarios.Select(ClaveHorario).Distinct().Count() == horarios.Count;

    private static string ClaveHorario(HorarioAtencionDto horario) =>
        horario.Fecha?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
        ?? horario.DiaSemana.ToString(CultureInfo.InvariantCulture);

    private static bool HorarioValido(ConfiguracionDto config, HorarioAtencionDto? horario) =>
        horario != null
        && horario.DiaSemana is >= 0 and <= 6
        && EsMinutoDelDia(horario.InicioMinutos)
        && EsMinutoDelDia(horario.FinMinutos)
        && PermiteReserva(config, horario);

    private static bool EsMinutoDelDia(int minutos) => minutos is >= 0 and < MinutosPorDia;

    private static bool PermiteReserva(ConfiguracionDto config, HorarioAtencionDto horario) =>
        !horario.Abierto
        || horario.FinMinutos - horario.InicioMinutos
            >= Math.Max(DuracionMinimaReserva, config.TiempoMinimoReservaMinutos);
}
