using Microsoft.EntityFrameworkCore;
using MantenimientoEntity = UCB_Hold.Server.Modules.Mantenimientos.Domain.Mantenimiento;
using UCB_Hold.Server.Modules.Inventario.Application;
using UCB_Hold.Server.Modules.Mantenimientos.Application;
using UCB_Hold.Server.Modules.Mantenimientos.Domain;
using UCB_Hold.Server.Shared.Kernel;
using UCB_Hold.Server.Shared.Persistence;
using UCB_Hold.Server.Shared.Configuration;

namespace UCB_Hold.Server.Modules.Mantenimientos.Infrastructure;

public class MantenimientoRepository : Repository<MantenimientoEntity, MantenimientoDto>, IMantenimientoRepository
{
    private readonly IEquipoConsultas _equipos;
    private readonly TimeZoneInfo _zona;

    public MantenimientoRepository(
        ApplicationDbContext dbContext,
        IMapper<MantenimientoEntity, MantenimientoDto> mapper,
        IEquipoConsultas equipos,
        RegionClock clock
    )
        : base(dbContext, mapper)
    {
        _equipos = equipos;
        _zona = clock.Zona;
    }

    public override async Task<List<MantenimientoDto>> GetAll()
    {
        var rows = await (
            from mantenimiento in DbContext.Mantenimientos.AsNoTracking()
            join empresa in DbContext.EmpresasMantenimiento.AsNoTracking()
                on mantenimiento.IdEmpresa equals empresa.Id
                into empresaJoin
            from empresa in empresaJoin.DefaultIfEmpty()
            join detalle in DbContext.DetallesMantenimientos.AsNoTracking()
                on mantenimiento.Id equals detalle.IdMantenimiento
                into detalleJoin
            from detalle in detalleJoin.DefaultIfEmpty()
            select new MantenimientoFila
            {
                Mantenimiento = mantenimiento,
                NombreEmpresa = empresa != null ? empresa.Nombre : null,
                TipoMantenimiento = detalle != null ? detalle.TipoMantenimiento : null,
                IdEquipo = detalle != null ? (int?)detalle.IdEquipo : null,
                DescripcionEquipo = detalle != null ? detalle.Descripcion : null,
            }
        ).ToListAsync();

        var equipos = await _equipos.Resumenes(rows.Select(row => row.IdEquipo).OfType<int>().Distinct().ToList());
        return rows.ConvertAll(row => row.ToDto(equipos));
    }

    public override Task<MantenimientoDto?> Get(int id) =>
        (
            from mantenimiento in DbContext.Mantenimientos.AsNoTracking()
            where mantenimiento.Id == id
            join empresa in DbContext.EmpresasMantenimiento.AsNoTracking()
                on mantenimiento.IdEmpresa equals empresa.Id
                into empresaJoin
            from empresa in empresaJoin.DefaultIfEmpty()
            select new MantenimientoDto
            {
                Id = mantenimiento.Id,
                IdEmpresa = mantenimiento.IdEmpresa,
                NombreEmpresaMantenimiento = empresa != null ? empresa.Nombre : null,
                FechaMantenimiento = mantenimiento.FechaMantenimiento,
                FechaFinalMantenimiento = mantenimiento.FechaFinalMantenimiento,
                Costo = mantenimiento.Costo,
                Descripcion = mantenimiento.Descripcion,
            }
        ).FirstOrDefaultAsync();

    public Task<bool> HayMantenimientoEnRango(
        IReadOnlyCollection<int> equipoIds,
        DateTime start,
        DateTime end,
        int? excludedMaintenanceId
    ) =>
        DbContext
            .DetallesMantenimientos.Join(
                DbContext.Mantenimientos.Where(PeriodoMantenimiento.Solapa(start, end, _zona)),
                detail => detail.IdMantenimiento,
                maintenance => maintenance.Id,
                (detail, maintenance) => new { Detail = detail, Maintenance = maintenance }
            )
            .AnyAsync(item =>
                equipoIds.Contains(item.Detail.IdEquipo)
                && item.Maintenance.Id != excludedMaintenanceId
            );

    public async Task AddDetalles(IReadOnlyCollection<DetalleMantenimiento> detalles)
    {
        DbContext.DetallesMantenimientos.AddRange(detalles);
        await DbContext.SaveChangesAsync();
    }

    public async Task ReplaceDetalles(int mantenimientoId, IReadOnlyCollection<DetalleMantenimiento> detalles)
    {
        DbContext.DetallesMantenimientos.RemoveRange(
            DbContext.DetallesMantenimientos.Where(detail => detail.IdMantenimiento == mantenimientoId)
        );
        await DbContext.SaveChangesAsync();
        await AddDetalles(detalles);
    }

    public Task<List<int>> EquiposEnMantenimiento(DateTime now, CancellationToken cancellationToken) =>
        (
            from detail in DbContext.DetallesMantenimientos.IgnoreQueryFilters()
            join maintenance in DbContext.Mantenimientos.Where(PeriodoMantenimiento.Incluye(now, _zona))
                on detail.IdMantenimiento equals maintenance.Id
            where
                !detail.EstadoEliminado
                && !maintenance.EstadoEliminado
            select detail.IdEquipo
        ).Distinct().ToListAsync(cancellationToken);

    protected override async Task CascadeDelete(MantenimientoEntity mantenimiento) =>
        await CascadeLeaf<DetalleMantenimiento>(d => d.IdMantenimiento == mantenimiento.Id);
}
