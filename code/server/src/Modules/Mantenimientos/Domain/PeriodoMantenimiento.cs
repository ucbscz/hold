using System.Linq.Expressions;

namespace UCB_Hold.Server.Modules.Mantenimientos.Domain;

public static class PeriodoMantenimiento
{
    private static readonly TimeSpan UltimoDia = TimeSpan.FromDays(1);

    public static DateTime Fin(DateTime fechaFinal) => fechaFinal.Date + UltimoDia;

    public static Expression<Func<Mantenimiento, bool>> Solapa(DateTime inicio, DateTime fin)
    {
        var finMinimo = inicio - UltimoDia;
        return mantenimiento => mantenimiento.FechaMantenimiento < fin && mantenimiento.FechaFinalMantenimiento > finMinimo;
    }

    public static Expression<Func<Mantenimiento, bool>> Incluye(DateTime instante)
    {
        var finMinimo = instante - UltimoDia;
        return mantenimiento => mantenimiento.FechaMantenimiento <= instante && mantenimiento.FechaFinalMantenimiento > finMinimo;
    }
}
