using Ardalis.Result;

namespace UCB_Hold.Server.Modules.Prestamos.Application;

public sealed class DisponibilidadCalendario(ICarritoRepository repository)
{
    public const int MaxGroupsPerRequest = 100;
    private const int MaxDiasConsultados = 42;

    public async Task<Result<List<DisponibilidadDiaDto>>> Consultar(
        DisponibilidadCalendarioDto request,
        CancellationToken cancellationToken
    )
    {
        var cantidadesSolicitadas = RequestedQuantities(request);

        if (cantidadesSolicitadas == null)
            return Result<List<DisponibilidadDiaDto>>.Invalid();

        var fechaInicio = request.FechaInicio!.Value;
        var fechaDesde = request.FechaDesde!.Value.Date;
        var fechaHasta = request.FechaHasta!.Value.Date;
        var duracion = request.FechaFin!.Value - fechaInicio;
        var ids = cantidadesSolicitadas.Keys.ToList();
        var totales = await repository.GetCantidadesByGrupos(ids, cancellationToken);
        var ocupados = await repository.GetEquiposOcupadosEnRango(
            ids,
            CombinarFechaYHora(fechaDesde, fechaInicio),
            CombinarFechaYHora(fechaHasta, fechaInicio).Add(duracion),
            cancellationToken
        );

        var resultado = new List<DisponibilidadDiaDto>();
        for (var fecha = fechaDesde; fecha <= fechaHasta; fecha = fecha.AddDays(1))
        {
            var inicio = CombinarFechaYHora(fecha, fechaInicio);
            var disponible = cantidadesSolicitadas.All(group =>
                totales.GetValueOrDefault(group.Key) - Ocupados(ocupados, group.Key, inicio, inicio.Add(duracion))
                >= group.Value
            );
            resultado.Add(new DisponibilidadDiaDto { Fecha = fecha, Disponible = disponible });
        }

        return Result<List<DisponibilidadDiaDto>>.Success(resultado);
    }

    private static int Ocupados(List<EquipoOcupado> ocupados, int grupoId, DateTime inicio, DateTime fin) =>
        ocupados
            .Where(item => item.IdGrupoEquipo == grupoId && item.FechaInicio < fin && item.FechaFin > inicio)
            .Select(item => item.IdEquipo)
            .Distinct()
            .Count();

    private static Dictionary<int, int>? RequestedQuantities(DisponibilidadCalendarioDto request)
    {
        if (!FechasCompletas(request) || request.Grupos.Count == 0 || !RangoValido(request))
            return null;

        var cantidades = request.Grupos
            .Where(group => group.IdGrupoEquipo > 0 && group.Cantidad > 0)
            .GroupBy(group => group.IdGrupoEquipo)
            .ToDictionary(group => group.Key, group => group.Sum(item => item.Cantidad));

        return cantidades.Count == 0 || cantidades.Count > MaxGroupsPerRequest ? null : cantidades;
    }

    private static bool FechasCompletas(DisponibilidadCalendarioDto request) =>
        request.FechaInicio != null
        && request.FechaFin != null
        && request.FechaDesde != null
        && request.FechaHasta != null;

    private static bool RangoValido(DisponibilidadCalendarioDto request)
    {
        var fechaDesde = request.FechaDesde!.Value.Date;
        var fechaHasta = request.FechaHasta!.Value.Date;

        return request.FechaFin > request.FechaInicio
            && fechaHasta >= fechaDesde
            && (fechaHasta - fechaDesde).TotalDays <= MaxDiasConsultados;
    }

    private static DateTime CombinarFechaYHora(DateTime fecha, DateTime hora) =>
        new(fecha.Year, fecha.Month, fecha.Day, hora.Hour, hora.Minute, hora.Second, DateTimeKind.Utc);
}
