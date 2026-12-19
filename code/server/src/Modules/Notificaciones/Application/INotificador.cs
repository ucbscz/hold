namespace UCB_Hold.Server.Modules.Notificaciones.Application;

public interface INotificador
{
    Task Create(
        string carnet,
        TipoNotificacion type,
        string title,
        string? content = null,
        string? detail = null,
        bool saveChanges = true
    );

    Task CreateMany(IReadOnlyCollection<NotificacionDto> notifications);

    Task CreateForAdmins(
        TipoNotificacion type,
        string title,
        string? content = null,
        string emitter = NotificacionService.SystemEmitter
    );
}
