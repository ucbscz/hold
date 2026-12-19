using UCB_Hold.Server.Modules.Auditoria.Domain;

namespace UCB_Hold.Server.Modules.Auditoria.Application;

public interface IAuditLogRepository
{
    Task Add(IReadOnlyCollection<AuditLog> logs, bool saveChanges = true);

    Task<List<AuditLogDto>> Find(AuditLogFilter filter);
}
