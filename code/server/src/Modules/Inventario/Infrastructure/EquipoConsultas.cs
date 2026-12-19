using Microsoft.EntityFrameworkCore;
using UCB_Hold.Server.Modules.Inventario.Application;
using UCB_Hold.Server.Shared.Persistence;

namespace UCB_Hold.Server.Modules.Inventario.Infrastructure;

public sealed class EquipoConsultas(ApplicationDbContext db) : IEquipoConsultas
{
    public Task<Dictionary<int, int>> IdsPorCodigoImt(IReadOnlyCollection<int> codigosImt) =>
        db.Equipos
            .Where(equipo => codigosImt.Contains(equipo.CodigoImt) && !equipo.EstadoEliminado)
            .ToDictionaryAsync(equipo => equipo.CodigoImt, equipo => equipo.Id);

    public Task<Dictionary<int, EquipoResumen>> Resumenes(IReadOnlyCollection<int> ids) =>
        (
            from equipo in db.Equipos.AsNoTracking()
            where ids.Contains(equipo.Id)
            join grupo in db.GruposEquipos.AsNoTracking()
                on equipo.IdGrupoEquipo equals grupo.Id
                into grupoJoin
            from grupo in grupoJoin.DefaultIfEmpty()
            select new { equipo.Id, equipo.CodigoImt, NombreGrupo = grupo != null ? grupo.Nombre : null }
        ).ToDictionaryAsync(row => row.Id, row => new EquipoResumen(row.CodigoImt, row.NombreGrupo));
}
