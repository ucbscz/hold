using System.Globalization;
using Microsoft.EntityFrameworkCore;
using ComponenteEntity = UCB_Hold.Server.Modules.Inventario.Domain.Componente;
using UCB_Hold.Server.Modules.Inventario.Application;
using UCB_Hold.Server.Shared.Persistence;

namespace UCB_Hold.Server.Modules.Inventario.Infrastructure;

public class ComponenteRepository : Repository<ComponenteEntity, ComponenteDto>
{
    public ComponenteRepository(ApplicationDbContext dbContext, ComponenteMapper mapper)
        : base(dbContext, mapper) { }

    public override async Task<List<ComponenteDto>> GetAll()
    {
        var rows = await QueryRows(DbContext.Componentes.AsNoTracking()).ToListAsync();
        return rows.ConvertAll(ToDto);
    }

    public override async Task<ComponenteDto?> Get(int id)
    {
        var row = await QueryRows(DbContext.Componentes.AsNoTracking().Where(c => c.Id == id))
            .FirstOrDefaultAsync();

        return row == null ? null : ToDto(row);
    }

    private IQueryable<ComponenteRow> QueryRows(IQueryable<ComponenteEntity> componentes) =>
        from componente in componentes
        join equipo in DbContext.Equipos.AsNoTracking()
            on componente.IdEquipo equals equipo.Id
            into equipoJoin
        from equipo in equipoJoin.DefaultIfEmpty()
        select new ComponenteRow(
            componente,
            equipo != null ? (int?)equipo.CodigoImt : null,
            equipo != null ? equipo.Descripcion : null
        );

    private static ComponenteDto ToDto(ComponenteRow row) =>
        new()
        {
            Id = row.Componente.Id,
            Nombre = row.Componente.Nombre,
            Modelo = row.Componente.Modelo,
            Tipo = row.Componente.Tipo,
            Descripcion = row.Componente.Descripcion,
            PrecioReferencia = row.Componente.PrecioReferencia,
            IdEquipo = row.Componente.IdEquipo,
            NombreEquipo = row.NombreEquipo,
            CodigoImtEquipo = row.CodigoImtEquipo?.ToString(CultureInfo.InvariantCulture),
            UrlDataSheet = row.Componente.UrlDataSheet,
        };

    private sealed record ComponenteRow(
        ComponenteEntity Componente,
        int? CodigoImtEquipo,
        string? NombreEquipo
    );
}
