using PrestamoEntity = UCB_Hold.Server.Modules.Prestamos.Domain.Prestamo;
using UCB_Hold.Server.Modules.Auditoria.Application;
using UCB_Hold.Server.Modules.Notificaciones.Application;

namespace UCB_Hold.Server.Modules.Prestamos.Application;

public sealed class PrestamosVencidos(
    IPrestamoEstadoRepository prestamos,
    IAuditLogger audit,
    INotificador notifications
)
{
    public async Task Procesar(DateTime now, CancellationToken cancellationToken)
    {
        var expired = await prestamos.GetExpiredPendingLoans(now, cancellationToken);

        if (expired.Count == 0)
            return;

        await prestamos.MarkAsRejected(DetalleNotificacionPrestamo.Ids(expired), cancellationToken);
        await audit.LogMany(
            expired
                .Select(loan => new AuditEntry(
                    AuditAccion.Rechazar,
                    nameof(PrestamoEntity),
                    DetalleNotificacionPrestamo.IdTexto(loan),
                    "Auto-rechazado por exceder fecha de inicio"
                ))
                .ToList()
        );
        await notifications.CreateMany(expired.Select(Notification).ToList());
    }

    private static NotificacionDto Notification(PrestamoDto loan) =>
        new()
        {
            CarnetUsuario = loan.CarnetUsuario,
            Tipo = nameof(TipoNotificacion.PrestamoRechazado),
            Titulo = "Préstamo rechazado",
            Contenido = "Tu solicitud fue rechazada automáticamente por exceder la fecha de inicio.",
            Detalle = DetalleNotificacionPrestamo.Build(
                loan,
                "La solicitud no fue recogida antes de la fecha de inicio acordada.",
                loan.FechaPrestamoEsperada
            ),
        };
}
