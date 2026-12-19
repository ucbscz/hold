using Microsoft.EntityFrameworkCore;
using UCB_Hold.Server.Modules.Auditoria.Application;
using UCB_Hold.Server.Shared.Kernel;

namespace UCB_Hold.Server.Modules.Auditoria.Infrastructure;

public static class AuditEntityLabels
{
    private const string NameColumn = "Nombre";

    public static Task<List<AuditEntityLabel>> ByName<TEntity>(
        IQueryable<TEntity> source,
        IReadOnlyCollection<int> ids
    )
        where TEntity : Entity =>
        source
            .AsNoTracking()
            .IgnoreQueryFilters()
            .Where(item => ids.Contains(item.Id))
            .Select(item => new AuditEntityLabel(item.Id, EF.Property<string>(item, NameColumn)))
            .ToListAsync();
}
