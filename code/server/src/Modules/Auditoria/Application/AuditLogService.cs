using System.IdentityModel.Tokens.Jwt;
using UCB_Hold.Server.Modules.Auditoria.Domain;
using UCB_Hold.Server.Shared.Kernel;

namespace UCB_Hold.Server.Modules.Auditoria.Application;

public class AuditLogService : IAuditLogger
{
    private readonly IAuditLogRepository _repository;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IAuditActorDirectory _users;

    public AuditLogService(
        IAuditLogRepository repository,
        IHttpContextAccessor httpContextAccessor,
        IAuditActorDirectory users
    )
    {
        _repository = repository;
        _httpContextAccessor = httpContextAccessor;
        _users = users;
    }

    public async Task Log(
        AuditAccion accion,
        string entidad,
        string? entidadId,
        string? detalle = null,
        bool saveChanges = true
    )
    {
        var actor = await GetActor();
        var entry = new AuditEntry(accion, entidad, entidadId, detalle);
        await _repository.Add([BuildLog(entry, actor, DateTime.UtcNow)], saveChanges);
    }

    public Task Created<T>(string entity, string? id, T current) =>
        Log(AuditAccion.Crear, entity, id, AuditChangeDetail.BuildCreated(current));

    public Task Updated<T>(string entity, string id, T? previous, T current) =>
        Log(
            AuditAccion.Editar,
            entity,
            id,
            previous is null ? null : AuditChangeDetail.Build(previous, current)
        );

    public Task Deleted<T>(string entity, string id, T? previous) =>
        Log(
            AuditAccion.Eliminar,
            entity,
            id,
            previous is null ? null : AuditChangeDetail.BuildDeleted(previous)
        );

    public async Task LogMany(IReadOnlyCollection<AuditEntry> entries)
    {
        if (entries.Count == 0)
            return;

        var actor = await GetActor();
        var now = DateTime.UtcNow;
        await _repository.Add(entries.Select(entry => BuildLog(entry, actor, now)).ToList());
    }

    public Task LogAsSystem(
        AuditAccion accion,
        string entidad,
        string? entidadId,
        string? detalle = null
    ) =>
        _repository.Add(
            [
                BuildLog(
                    new AuditEntry(accion, entidad, entidadId, detalle),
                    (SystemActor.Carnet, SystemActor.Nombre),
                    DateTime.UtcNow
                ),
            ]
        );

    private async Task<(string Carnet, string Nombre)> GetActor()
    {
        var user = _httpContextAccessor.HttpContext?.User;
        var carnet = user?.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;

        if (string.IsNullOrWhiteSpace(carnet))
            return (SystemActor.Carnet, SystemActor.Nombre);

        var name = await _users.GetDisplayName(carnet);
        return (carnet, string.IsNullOrWhiteSpace(name) ? carnet : name);
    }

    private static AuditLog BuildLog(
        AuditEntry entry,
        (string Carnet, string Nombre) actor,
        DateTime timestamp
    ) =>
        new()
        {
            AdminCarnet = actor.Carnet,
            AdminNombre = actor.Nombre,
            Accion = entry.Accion.ToString(),
            Entidad = entry.Entidad,
            EntidadId = entry.EntidadId,
            Detalle = entry.Detalle,
            Timestamp = timestamp,
        };
}
