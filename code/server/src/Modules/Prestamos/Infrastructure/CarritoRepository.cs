using Microsoft.EntityFrameworkCore;
using UCB_Hold.Server.Modules.Inventario.Domain;
using UCB_Hold.Server.Modules.Prestamos.Application;
using UCB_Hold.Server.Modules.Prestamos.Domain;
using UCB_Hold.Server.Shared.Persistence;
using UCB_Hold.Server.Modules.Mantenimientos.Domain;
using UCB_Hold.Server.Shared.Configuration;

namespace UCB_Hold.Server.Modules.Prestamos.Infrastructure;

public class CarritoRepository : ICarritoRepository
{
    private readonly ApplicationDbContext _dbContext;
    private readonly TimeZoneInfo _zona;

    public CarritoRepository(ApplicationDbContext dbContext, RegionClock clock)
    {
        _dbContext = dbContext;
        _zona = clock.Zona;
    }

    public async Task<Dictionary<int, int>> GetCantidadesByGrupos(
        List<int> grupoIds,
        CancellationToken cancellationToken = default
    )
    {
        if (grupoIds.Count == 0)
            return [];

        return await _dbContext
            .Equipos.AsNoTracking()
            .Where(e =>
                grupoIds.Contains(e.IdGrupoEquipo)
                && !e.EstadoEliminado
                && e.EstadoEquipo == EstadoEquipo.Operativo
            )
            .GroupBy(e => e.IdGrupoEquipo)
            .Select(group => new { GrupoId = group.Key, Cantidad = group.Count() })
            .ToDictionaryAsync(
                group => group.GrupoId,
                group => group.Cantidad,
                cancellationToken
            );
    }

    public async Task<List<EquipoOcupado>> GetEquiposOcupadosEnRango(
        List<int> grupoIds,
        DateTime fechaInicio,
        DateTime fechaFin,
        CancellationToken cancellationToken = default
    )
    {
        var prestamos = await (
            from detalle in _dbContext.DetallesPrestamos.AsNoTracking()
            join prestamo in _dbContext.Prestamos.AsNoTracking()
                on detalle.IdPrestamo equals prestamo.Id
            join equipo in _dbContext.Equipos.AsNoTracking() on detalle.IdEquipo equals equipo.Id
            where grupoIds.Contains(equipo.IdGrupoEquipo)
                && EstadosDeOcupacion.Bloqueantes.Contains(prestamo.EstadoPrestamo)
                && prestamo.FechaPrestamoEsperada < fechaFin
                && prestamo.FechaDevolucionEsperada > fechaInicio
            select new EquipoOcupado(
                equipo.IdGrupoEquipo,
                equipo.Id,
                prestamo.FechaPrestamoEsperada,
                prestamo.FechaDevolucionEsperada
            )
        ).ToListAsync(cancellationToken);

        var mantenimientos = await (
            from detalle in _dbContext.DetallesMantenimientos.AsNoTracking()
            join mantenimiento in _dbContext.Mantenimientos.AsNoTracking().Where(PeriodoMantenimiento.Solapa(fechaInicio, fechaFin, _zona))
                on detalle.IdMantenimiento equals mantenimiento.Id
            join equipo in _dbContext.Equipos.AsNoTracking() on detalle.IdEquipo equals equipo.Id
            where grupoIds.Contains(equipo.IdGrupoEquipo)
            select new { equipo.IdGrupoEquipo, equipo.Id, mantenimiento.FechaMantenimiento, mantenimiento.FechaFinalMantenimiento }
        ).ToListAsync(cancellationToken);

        prestamos.AddRange(mantenimientos.Select(item =>
        {
            var (inicio, fin) = PeriodoMantenimiento.Intervalo(item.FechaMantenimiento, item.FechaFinalMantenimiento, _zona);
            return new EquipoOcupado(item.IdGrupoEquipo, item.Id, inicio, fin);
        }));
        return prestamos;
    }
}
