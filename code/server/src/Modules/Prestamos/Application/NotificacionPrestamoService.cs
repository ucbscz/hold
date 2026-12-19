using UCB_Hold.Server.Modules.Notificaciones.Application;
using UCB_Hold.Server.Modules.Prestamos.Domain;

namespace UCB_Hold.Server.Modules.Prestamos.Application;

public sealed class NotificacionPrestamoService
{
    private readonly INotificador _notifications;

    public NotificacionPrestamoService(INotificador notifications) => _notifications = notifications;

    public async Task NotifyStatusChange(
        int prestamoId,
        string carnet,
        EstadoPrestamo estado,
        string? observacion,
        RetornoEquipos? retorno,
        string emitter
    )
    {
        var message = StatusMessage(estado, observacion, retorno);

        if (message == null)
            return;

        await _notifications.Create(
            carnet,
            message.Tipo,
            message.Titulo,
            message.Contenido,
            NotificacionService.BuildEmitterDetail(emitter, message.Detalle, prestamoId)
        );
    }

    public Task NotifyAutomaticUnblock(string carnet) =>
        _notifications.Create(
            carnet,
            TipoNotificacion.UsuarioDesbloqueado,
            "Cuenta desbloqueada para reservas",
            "Tu cuenta fue desbloqueada porque ya no tienes préstamos atrasados.",
            NotificacionService.BuildEmitterDetail(
                NotificacionService.SystemEmitter,
                "Todos los préstamos atrasados fueron regularizados."
            )
        );

    private static StatusMessageData? StatusMessage(
        EstadoPrestamo estado,
        string? observacion,
        RetornoEquipos? retorno
    ) =>
        estado switch
        {
            EstadoPrestamo.Aprobado => Aprobado(observacion),
            EstadoPrestamo.Rechazado => Rechazado(observacion),
            EstadoPrestamo.Finalizado when retorno?.HasDamagedEquipment == true => new StatusMessageData(
                TipoNotificacion.EquipoObservacion,
                "Equipo marcado como inoperativo",
                retorno.UserMessage,
                observacion ?? "Equipo devuelto con observaciones."
            ),
            _ => null,
        };

    private static StatusMessageData Aprobado(string? observacion) =>
        string.IsNullOrWhiteSpace(observacion)
            ? new StatusMessageData(
                TipoNotificacion.PrestamoAprobado,
                "Préstamo aprobado",
                "Tu solicitud de préstamo fue aprobada. Ya puedes revisar los detalles de recogida.",
                "Solicitud aprobada."
            )
            : new StatusMessageData(
                TipoNotificacion.PrestamoAprobado,
                "Préstamo aprobado",
                $"Tu solicitud de préstamo fue aprobada. Detalle: {observacion.Trim()}",
                observacion.Trim()
            );

    private static StatusMessageData Rechazado(string? observacion) =>
        new(
            TipoNotificacion.PrestamoRechazado,
            "Préstamo rechazado",
            string.IsNullOrWhiteSpace(observacion)
                ? "Tu solicitud de préstamo fue rechazada."
                : $"Tu solicitud de préstamo fue rechazada: {observacion}",
            observacion ?? "Solicitud rechazada."
        );

    private sealed record StatusMessageData(
        TipoNotificacion Tipo,
        string Titulo,
        string? Contenido,
        string Detalle
    );
}
