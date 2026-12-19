using UCB_Hold.Server.Modules.Configuracion.Domain;
using UCB_Hold.Server.Shared.Configuration;

namespace UCB_Hold.Server.Modules.Prestamos.Application;

public sealed class HorarioReserva
{
    private readonly RegionClock _clock;

    public HorarioReserva(RegionClock clock) => _clock = clock;

    public string Mensaje =>
        $"Selecciona una fecha y hora dentro del horario de atención autorizado (hora de {_clock.Name})";

    public bool EsValido(DateTime inicio, DateTime fin, ConfiguracionSistema config)
    {
        var inicioLocal = _clock.ToLocal(inicio);
        var finLocal = _clock.ToLocal(fin);
        var mismoDia = inicioLocal.Date == finLocal.Date;

        return fin > inicio
            && DentroHorario(inicioLocal, config, false, mismoDia)
            && DentroHorario(finLocal, config, true, mismoDia);
    }

    public bool MismoDia(DateTime inicio, DateTime fin) =>
        _clock.ToLocal(inicio).Date == _clock.ToLocal(fin).Date;

    private static bool DentroHorario(
        DateTime fecha,
        ConfiguracionSistema config,
        bool devolucion,
        bool mismoDia
    )
    {
        var (abierto, inicio, fin) = HorarioDelDia(fecha, config);
        var minutos = fecha.TimeOfDay.TotalMinutes;
        return abierto
            && minutos >= inicio
            && AntesDelCierre(minutos, fin, config.TiempoMinimoReservaMinutos, devolucion, mismoDia);
    }

    private static (bool Abierto, int Inicio, int Fin) HorarioDelDia(DateTime fecha, ConfiguracionSistema config)
    {
        var horario = config.Horarios.FirstOrDefault(h => h.Fecha == DateOnly.FromDateTime(fecha))
            ?? config.Horarios.FirstOrDefault(h => h.Fecha == null && h.DiaSemana == (int)fecha.DayOfWeek);

        return horario == null
            ? (fecha.DayOfWeek != DayOfWeek.Sunday, config.HorarioInicioMinutos, config.HorarioFinMinutos)
            : (horario.Abierto, horario.InicioMinutos, horario.FinMinutos);
    }

    private static bool AntesDelCierre(
        double minutos,
        int fin,
        int tiempoMinimo,
        bool devolucion,
        bool mismoDia
    )
    {
        if (devolucion)
            return minutos <= fin;

        return mismoDia ? minutos <= fin - tiempoMinimo : minutos < fin;
    }
}
