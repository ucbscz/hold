using UCB_Hold.Server.Shared.Kernel;

namespace UCB_Hold.Server.Modules.Auditoria.Application;

public interface IAuditLogger : IAuditTrail
{
    Task Log(
        AuditAccion accion,
        string entidad,
        string? entidadId,
        string? detalle = null,
        bool saveChanges = true
    );

    Task LogMany(IReadOnlyCollection<AuditEntry> entries);

    Task LogAsSystem(AuditAccion accion, string entidad, string? entidadId, string? detalle = null);
}
