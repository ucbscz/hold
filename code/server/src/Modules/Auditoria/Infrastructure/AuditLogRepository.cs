using Microsoft.EntityFrameworkCore;
using UCB_Hold.Server.Modules.Auditoria.Application;
using UCB_Hold.Server.Modules.Auditoria.Domain;
using UCB_Hold.Server.Shared.Persistence;

namespace UCB_Hold.Server.Modules.Auditoria.Infrastructure;

public class AuditLogRepository : IAuditLogRepository
{
    private readonly ApplicationDbContext _db;

    public AuditLogRepository(ApplicationDbContext db) => _db = db;

    public async Task Add(IReadOnlyCollection<AuditLog> logs, bool saveChanges = true)
    {
        _db.AuditLogs.AddRange(logs);
        if (saveChanges)
            await SaveAsSystem();
    }

    public Task<List<AuditLogDto>> Find(AuditLogFilter filter) =>
        AuditLogQuery.Apply(_db.AuditLogs.AsNoTracking(), filter)
            .OrderByDescending(a => a.Timestamp)
            .Take(AuditLogFilter.MaxResults)
            .Select(a => new AuditLogDto
            {
                Id = a.Id,
                AdminCarnet = a.AdminCarnet,
                AdminNombre = a.AdminNombre,
                Accion = a.Accion,
                Entidad = a.Entidad,
                EntidadId = a.EntidadId,
                Detalle = a.Detalle,
                Timestamp = a.Timestamp,
            })
            .ToListAsync();

    private async Task SaveAsSystem()
    {
        await using var _ = await _db.RunAsSystemAsync();
        await _db.SaveChangesAsync();
    }
}
