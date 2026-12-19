namespace UCB_Hold.Server.Modules.Auditoria.Application;

public sealed class AuditEntityNameResolver
{
    private readonly IReadOnlyList<IAuditEntityNames> _entityNames;

    public AuditEntityNameResolver(IEnumerable<IAuditEntityNames> entityNames) =>
        _entityNames = entityNames.ToList();

    public async Task Populate(IReadOnlyCollection<AuditLogDto> logs)
    {
        foreach (var entityLogs in logs.GroupBy(log => log.Entidad ?? string.Empty))
        {
            var names = await FindNames(
                entityLogs.Key,
                entityLogs.Select(log => log.EntidadId).OfType<string>().ToHashSet()
            );

            foreach (var log in entityLogs)
                log.EntidadNombre = NameOf(log, names);
        }
    }

    private static string? NameOf(AuditLogDto log, Dictionary<string, string> names) =>
        log.EntidadId != null ? names.GetValueOrDefault(log.EntidadId) : null;

    private async Task<Dictionary<string, string>> FindNames(string entity, HashSet<string> ids)
    {
        if (ids.Count == 0)
            return [];

        foreach (var provider in _entityNames)
        {
            var names = await provider.FindNames(entity, ids);
            if (names != null)
                return names;
        }

        return [];
    }
}
