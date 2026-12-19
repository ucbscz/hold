using UCB_Hold.Server.Modules.Notificaciones.Application;

namespace UCB_Hold.Server.Modules.Prestamos.Application;

public sealed class RecordatoriosDevolucion(IPrestamoEstadoRepository prestamos, INotificador notifications)
{
    public async Task Procesar(DateTime now, int reminderMinutes, CancellationToken cancellationToken)
    {
        var dueSoon = await prestamos.GetLoansDueForReminder(
            now,
            now.AddMinutes(reminderMinutes),
            cancellationToken
        );

        if (dueSoon.Count == 0)
            return;

        await prestamos.MarkReminderSent(DetalleNotificacionPrestamo.Ids(dueSoon), cancellationToken);
        await notifications.CreateMany(
            dueSoon
                .Select(loan => new NotificacionDto
                {
                    CarnetUsuario = loan.CarnetUsuario,
                    Tipo = nameof(TipoNotificacion.RecordatorioDevolucion),
                    Titulo = "Recordatorio de devolución",
                    Contenido =
                        $"Tu préstamo vence en menos de {reminderMinutes} minutos. No olvides devolver los equipos a tiempo.",
                })
                .ToList()
        );
    }
}
