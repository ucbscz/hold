using Microsoft.EntityFrameworkCore;
using UCB_Hold.Server.Modules.Auditoria.Application;
using UCB_Hold.Server.Modules.Auditoria.Infrastructure;
using UCB_Hold.Server.Modules.Mantenimientos.Domain;
using UCB_Hold.Server.Shared.Persistence;

namespace UCB_Hold.Server.Modules.Mantenimientos.Infrastructure;

public sealed class MantenimientosAuditNames(ApplicationDbContext db) : IAuditEntityNames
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
            [nameof(EmpresaMantenimiento)] = ids => AuditEntityLabels.ByName(db.EmpresasMantenimiento, ids),
            [nameof(Mantenimiento)] = MaintenanceNames,
        };

    private Task<List<AuditEntityLabel>> MaintenanceNames(HashSet<int> ids) =>
        (
            from maintenance in db.Mantenimientos.AsNoTracking().IgnoreQueryFilters()
            join company in db.EmpresasMantenimiento.AsNoTracking().IgnoreQueryFilters()
                on maintenance.IdEmpresa equals company.Id
            where ids.Contains(maintenance.Id)
            select new AuditEntityLabel(maintenance.Id, "Mantenimiento con " + company.Nombre)
        ).ToListAsync();
}
