using Microsoft.EntityFrameworkCore;
using UCB_Hold.Server.Modules.Inventario.Domain;
using UCB_Hold.Server.Modules.Prestamos.Application;
using UCB_Hold.Server.Modules.Prestamos.Domain;
using UCB_Hold.Server.Shared.Persistence;

namespace UCB_Hold.Server.Modules.Prestamos.Infrastructure;

internal sealed class RetornoDeEquipos(ApplicationDbContext dbContext)
{
    public async Task<List<EquipoRetornado>> Apply(
        int prestamoId,
        IReadOnlyDictionary<int, EstadoEquipo> statesByCode,
        CancellationToken cancellationToken
    )
    {
        var details = await dbContext
            .DetallesPrestamos.Where(detail => detail.IdPrestamo == prestamoId && detail.IdEquipo != null)
            .ToDictionaryAsync(detail => detail.IdEquipo!.Value, cancellationToken);
        var equipmentIds = details.Keys.ToList();
        var equipment = await dbContext
            .Equipos.Where(item => equipmentIds.Contains(item.Id))
            .ToListAsync(cancellationToken);
        var groups = await GroupNames(equipment, cancellationToken);

        var returned = equipment
            .Where(item => statesByCode.ContainsKey(item.CodigoImt))
            .Select(item => Return(item, details.GetValueOrDefault(item.Id), statesByCode[item.CodigoImt], groups))
            .ToList();

        await dbContext.SaveChangesAsync(cancellationToken);
        return returned;
    }

    private Task<Dictionary<int, string>> GroupNames(List<Equipo> equipment, CancellationToken cancellationToken)
    {
        var groupIds = equipment.Select(item => item.IdGrupoEquipo).ToHashSet();
        return dbContext
            .GruposEquipos.Where(group => groupIds.Contains(group.Id))
            .ToDictionaryAsync(group => group.Id, group => group.Nombre, cancellationToken);
    }

    private static EquipoRetornado Return(
        Equipo equipment,
        DetallePrestamo? detail,
        EstadoEquipo state,
        Dictionary<int, string> groups
    )
    {
        equipment.EstadoEquipo = state;

        if (detail != null)
            detail.EstadoEquipoRetorno = state;

        return new EquipoRetornado(equipment.CodigoImt, groups.GetValueOrDefault(equipment.IdGrupoEquipo), state);
    }
}
