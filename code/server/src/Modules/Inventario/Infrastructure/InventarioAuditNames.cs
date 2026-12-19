using Microsoft.EntityFrameworkCore;
using UCB_Hold.Server.Modules.Auditoria.Application;
using UCB_Hold.Server.Modules.Auditoria.Infrastructure;
using UCB_Hold.Server.Modules.Inventario.Application;
using UCB_Hold.Server.Modules.Inventario.Domain;
using UCB_Hold.Server.Shared.Persistence;

namespace UCB_Hold.Server.Modules.Inventario.Infrastructure;

public sealed class InventarioAuditNames(ApplicationDbContext db, EquipmentLabels labels)
    : IAuditEntityNames
{
    public async Task<Dictionary<string, string>?> FindNames(
        string entity,
        IReadOnlyCollection<string> ids
    )
    {
        var lookup = Lookups().GetValueOrDefault(entity);
        return lookup == null ? null : AuditEntityLabel.ToNames(await lookup(AuditEntityLabel.NumericIds(ids)));
    }

    private Dictionary<string, Func<HashSet<int>, Task<List<AuditEntityLabel>>>> Lookups() =>
        new()
        {
            [nameof(Ambiente)] = ids => AuditEntityLabels.ByName(db.Ambientes, ids),
            [nameof(Procedencia)] = ids => AuditEntityLabels.ByName(db.Procedencias, ids),
            [nameof(Categoria)] = ids => AuditEntityLabels.ByName(db.Categorias, ids),
            [nameof(GrupoEquipo)] = ids => AuditEntityLabels.ByName(db.GruposEquipos, ids),
            [nameof(Mueble)] = ids => AuditEntityLabels.ByName(db.Muebles, ids),
            [nameof(Gavetero)] = ids => AuditEntityLabels.ByName(db.Gaveteros, ids),
            [nameof(Accesorio)] = ids => AuditEntityLabels.ByName(db.Accesorios, ids),
            [nameof(Componente)] = ids => AuditEntityLabels.ByName(db.Componentes, ids),
            [nameof(Equipo)] = EquipmentNames,
        };

    private Task<List<AuditEntityLabel>> EquipmentNames(HashSet<int> ids)
    {
        var codePrefix = labels.InternalCodePrefix;
        return db.Equipos.AsNoTracking()
            .IgnoreQueryFilters()
            .Where(item => ids.Contains(item.Id))
            .Select(item => new AuditEntityLabel(
                item.Id,
                codePrefix + item.CodigoImt + " · " + (item.GrupoEquipo != null ? item.GrupoEquipo.Nombre : "Equipo")
            ))
            .ToListAsync();
    }
}
