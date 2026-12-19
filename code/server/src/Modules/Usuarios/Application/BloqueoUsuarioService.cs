using Ardalis.Result;
using UsuarioEntity = UCB_Hold.Server.Modules.Usuarios.Domain.Usuario;
using UCB_Hold.Server.Modules.Auditoria.Application;
using UCB_Hold.Server.Modules.Notificaciones.Application;
using UCB_Hold.Server.Shared.Caching;

namespace UCB_Hold.Server.Modules.Usuarios.Application;

public sealed class BloqueoUsuarioService(
    IUsuarioRepository repository,
    IUsuarioConsultas consultas,
    IAuditLogger audit,
    NotificacionService notifications,
    CacheRepository cacheRepository
)
{
    public async Task<Result<object>> SetBlocked(
        string carnet,
        bool isBlocked,
        string? blockReason,
        bool isAdmin,
        string? actorCarnet = null,
        bool isLabAdmin = false,
        CancellationToken cancellationToken = default
    )
    {
        if (!isAdmin)
            return Result<object>.Forbidden();

        var user = await repository.GetTrackedByCarnet(carnet, cancellationToken);

        if (user == null)
            return Result<object>.NotFound();

        if (isLabAdmin && ManagementRoles.Includes(user.Rol))
            return Result<object>.Forbidden();

        await ApplyBlock(user, isBlocked, blockReason, cancellationToken);
        await Notify(carnet, NotificacionBloqueo.Para(isBlocked, blockReason), actorCarnet, cancellationToken);

        await repository.SaveChanges(cancellationToken);
        _ = cacheRepository.Remove(CacheKeys.Usuario(carnet), CancellationToken.None);

        return Result<object>.Success(null!);
    }

    private async Task ApplyBlock(
        UsuarioEntity user,
        bool isBlocked,
        string? blockReason,
        CancellationToken cancellationToken
    )
    {
        var previousAuditState = new { user.Bloqueado, user.MotivoBloqueo };
        user.CambiarBloqueo(isBlocked, blockReason);
        await repository.UpdateEntity(user, saveChanges: false, cancellationToken: cancellationToken);

        await audit.Log(
            isBlocked ? AuditAccion.Bloquear : AuditAccion.Desbloquear,
            typeof(UsuarioEntity).Name,
            user.Carnet,
            AuditChangeDetail.Build(previousAuditState, new { user.Bloqueado, user.MotivoBloqueo }),
            saveChanges: false
        );
    }

    private async Task Notify(
        string carnet,
        NotificacionBloqueo notification,
        string? actorCarnet,
        CancellationToken cancellationToken
    )
    {
        var actorName = string.IsNullOrWhiteSpace(actorCarnet)
            ? null
            : await consultas.GetDisplayName(actorCarnet, cancellationToken);

        await notifications.Create(
            carnet,
            notification.Tipo,
            notification.Titulo,
            notification.Contenido,
            NotificacionService.BuildEmitterDetail(actorName ?? NotificacionService.SystemEmitter, notification.Motivo),
            saveChanges: false
        );
    }
}
