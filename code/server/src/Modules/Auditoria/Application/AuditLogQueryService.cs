using Ardalis.Result;

namespace UCB_Hold.Server.Modules.Auditoria.Application;

public class AuditLogQueryService
{
    private static readonly string[] EntidadesVisiblesParaGestion = ["Prestamo", "Usuario"];

    private readonly IAuditLogRepository _repository;
    private readonly AuditEntityNameResolver _names;

    public AuditLogQueryService(IAuditLogRepository repository, AuditEntityNameResolver names)
    {
        _repository = repository;
        _names = names;
    }

    public async Task<Result<List<AuditLogDto>>> GetFiltered(
        bool esAdministrador,
        string? entidad,
        string? actor,
        string? accion,
        DateTime? desde,
        DateTime? hasta,
        string? buscar = null
    )
    {
        if (!esAdministrador && !EntidadesVisiblesParaGestion.Contains(entidad))
            return Result<List<AuditLogDto>>.Forbidden();

        var logs = await _repository.Find(
            AuditLogFilter.Create(entidad, actor, accion, desde, hasta, buscar)
        );
        await _names.Populate(logs);

        return Result<List<AuditLogDto>>.Success(logs);
    }
}
