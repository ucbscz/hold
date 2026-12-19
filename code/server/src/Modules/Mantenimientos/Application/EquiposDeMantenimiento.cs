using UCB_Hold.Server.Modules.Inventario.Application;
using UCB_Hold.Server.Modules.Mantenimientos.Domain;
using UCB_Hold.Server.Shared.Configuration;

namespace UCB_Hold.Server.Modules.Mantenimientos.Application;

public class EquiposDeMantenimiento(
    IMantenimientoRepository repository,
    IEquipoConsultas equipos,
    IOcupacionPorPrestamos prestamos,
    RegionClock clock
)
{
    public async Task<bool> HayConflicto(MantenimientoDto dto, int? excludedMaintenanceId)
    {
        var codigos = dto.CodigoImt ?? [];

        if (dto.FechaMantenimiento is not DateTime start || dto.FechaFinalMantenimiento is not DateTime end)
            return false;
        if (codigos.Length == 0)
            return false;
        var (inicio, fin) = PeriodoMantenimiento.Intervalo(clock.ToLocal(start), clock.ToLocal(end), clock.Zona);
        if (await prestamos.HayPrestamoEnRango(codigos, inicio, fin))
            return true;

        var ids = await equipos.IdsPorCodigoImt(codigos);
        return await repository.HayMantenimientoEnRango(ids.Values, inicio, fin, excludedMaintenanceId);
    }

    public async Task Agregar(int mantenimientoId, MantenimientoDto dto) =>
        await repository.AddDetalles(await Detalles(mantenimientoId, dto));

    public async Task Reemplazar(int mantenimientoId, MantenimientoDto dto)
    {
        if (dto.CodigoImt is { Length: > 0 })
            await repository.ReplaceDetalles(mantenimientoId, await Detalles(mantenimientoId, dto));
    }

    private async Task<List<DetalleMantenimiento>> Detalles(int mantenimientoId, MantenimientoDto dto)
    {
        var codigos = dto.CodigoImt ?? [];
        var ids = await equipos.IdsPorCodigoImt(codigos);

        return codigos
            .Select((codigo, index) => (codigo, index))
            .Where(item => ids.ContainsKey(item.codigo))
            .Select(item => new DetalleMantenimiento
            {
                IdMantenimiento = mantenimientoId,
                IdEquipo = ids[item.codigo],
                TipoMantenimiento = dto.TiposMantenimiento?.ElementAtOrDefault(item.index),
                Descripcion = dto.DescripcionesEquipo?.ElementAtOrDefault(item.index),
                EstadoEliminado = false,
            })
            .ToList();
    }
}
