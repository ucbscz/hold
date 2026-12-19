using System.Linq.Expressions;

namespace UCB_Hold.Server.Modules.Mantenimientos.Domain;

public static class PeriodoMantenimiento
{
    private static readonly TimeSpan UnDia = TimeSpan.FromDays(1);

    public static (DateTime Inicio, DateTime Fin) Intervalo(DateTime primerDia, DateTime ultimoDia, TimeZoneInfo zona) =>
        (Utc(primerDia, zona), Utc(ultimoDia.Date + UnDia, zona));

    public static Expression<Func<Mantenimiento, bool>> Solapa(DateTime inicio, DateTime fin, TimeZoneInfo zona)
    {
        var finLocal = Local(fin, zona);
        var ultimoDiaMinimo = Local(inicio, zona) - UnDia;
        return mantenimiento =>
            mantenimiento.FechaMantenimiento < finLocal && mantenimiento.FechaFinalMantenimiento > ultimoDiaMinimo;
    }

    public static Expression<Func<Mantenimiento, bool>> Incluye(DateTime instante, TimeZoneInfo zona)
    {
        var local = Local(instante, zona);
        var ultimoDiaMinimo = local - UnDia;
        return mantenimiento =>
            mantenimiento.FechaMantenimiento <= local && mantenimiento.FechaFinalMantenimiento > ultimoDiaMinimo;
    }

    private static DateTime Local(DateTime utc, TimeZoneInfo zona) =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), zona);

    private static DateTime Utc(DateTime dia, TimeZoneInfo zona) =>
        TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(dia.Date, DateTimeKind.Unspecified), zona);
}
