using System.Globalization;
using Microsoft.EntityFrameworkCore;
using AccesorioEntity = UCB_Hold.Server.Modules.Inventario.Domain.Accesorio;
using UCB_Hold.Server.Modules.Inventario.Application;
using UCB_Hold.Server.Shared.Persistence;

namespace UCB_Hold.Server.Modules.Inventario.Infrastructure;

public class AccesorioRepository : Repository<AccesorioEntity, AccesorioDto>
{
    public AccesorioRepository(ApplicationDbContext dbContext, AccesorioMapper mapper)
        : base(dbContext, mapper) { }

    public override async Task<List<AccesorioDto>> GetAll()
    {
        var rows = await WithEquipo(DbContext.Accesorios.AsNoTracking()).ToListAsync();
        return rows.ConvertAll(row => ToDto(row.Accesorio, row.CodigoImt, row.NombreEquipo));
    }

    public override async Task<AccesorioDto?> Get(int id)
    {
        var row = await WithEquipo(
                DbContext.Accesorios.AsNoTracking().Where(accesorio => accesorio.Id == id)
            )
            .FirstOrDefaultAsync();

        return row == null ? null : ToDto(row.Accesorio, row.CodigoImt, row.NombreEquipo);
    }

    private sealed record AccesorioRow(AccesorioEntity Accesorio, int CodigoImt, string? NombreEquipo);

    private IQueryable<AccesorioRow> WithEquipo(IQueryable<AccesorioEntity> accesorios) =>
        accesorios.Join(
            DbContext.Equipos,
            accesorio => accesorio.IdEquipo,
            equipo => equipo.Id,
            (accesorio, equipo) => new AccesorioRow(accesorio, equipo.CodigoImt, equipo.Descripcion)
        );

    private static AccesorioDto ToDto(
        AccesorioEntity accesorio,
        int codigoImt,
        string? nombreEquipo
    ) =>
        new()
        {
            Id = accesorio.Id,
            Nombre = accesorio.Nombre,
            Modelo = accesorio.Modelo,
            Tipo = accesorio.Tipo,
            Descripcion = accesorio.Descripcion,
            Precio = accesorio.Precio,
            UrlDataSheet = accesorio.UrlDataSheet,
            IdEquipo = accesorio.IdEquipo,
            CodigoImtEquipoAsociado = codigoImt.ToString(CultureInfo.InvariantCulture),
            NombreEquipoAsociado = nombreEquipo,
        };
}
