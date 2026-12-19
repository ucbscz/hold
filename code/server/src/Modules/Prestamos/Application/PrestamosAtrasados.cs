using PrestamoEntity = UCB_Hold.Server.Modules.Prestamos.Domain.Prestamo;
using UsuarioEntity = UCB_Hold.Server.Modules.Usuarios.Domain.Usuario;
using UCB_Hold.Server.Modules.Auditoria.Application;
using UCB_Hold.Server.Modules.Notificaciones.Application;
using UCB_Hold.Server.Modules.Usuarios.Application;

namespace UCB_Hold.Server.Modules.Prestamos.Application;

public sealed class PrestamosAtrasados
{
    private readonly IPrestamoEstadoRepository _prestamos;
    private readonly IUsuarioConsultas _usuarios;
    private readonly IUsuarioBloqueo _bloqueo;
    private readonly IAuditLogger _audit;
    private readonly INotificador _notifications;

    public PrestamosAtrasados(
        IPrestamoEstadoRepository prestamos,
        IUsuarioConsultas usuarios,
        IUsuarioBloqueo bloqueo,
        IAuditLogger audit,
        INotificador notifications
    )
    {
        _prestamos = prestamos;
        _usuarios = usuarios;
        _bloqueo = bloqueo;
        _audit = audit;
        _notifications = notifications;
    }

    public async Task Procesar(DateTime now, int minutosGracia, CancellationToken cancellationToken)
    {
        var overdue = await _prestamos.GetOverdueLoans(now.AddMinutes(-minutosGracia), cancellationToken);

        if (overdue.Count == 0)
            return;

        await _prestamos.MarkAsOverdue(DetalleNotificacionPrestamo.Ids(overdue), cancellationToken);
        var newlyBlockedCarnets = await BlockOverdueUsers(overdue, cancellationToken);

        await _audit.LogMany(AuditEntries(overdue, newlyBlockedCarnets));
        await _notifications.CreateMany(overdue.Select(Notification).ToList());
        await _notifications.CreateForAdmins(
            TipoNotificacion.AdminPrestamoAtrasado,
            "Préstamo atrasado",
            $"Hay {overdue.Count} préstamo(s) atrasado(s) sin devolver."
        );
    }

    private async Task<List<string>> BlockOverdueUsers(
        List<PrestamoDto> overdue,
        CancellationToken cancellationToken
    )
    {
        var affectedCarnets = overdue.Select(loan => loan.CarnetUsuario ?? string.Empty)
            .Where(carnet => !string.IsNullOrWhiteSpace(carnet))
            .Distinct()
            .ToList();
        var newlyBlockedCarnets = await _usuarios.GetUnblockedCarnets(affectedCarnets, cancellationToken);

        await _bloqueo.SetBlockedStatus(
            newlyBlockedCarnets,
            true,
            AutomaticBlockReasons.OverdueLoan,
            cancellationToken
        );

        return newlyBlockedCarnets;
    }

    private static List<AuditEntry> AuditEntries(List<PrestamoDto> overdue, List<string> newlyBlockedCarnets) =>
        overdue
            .Select(loan => new AuditEntry(
                AuditAccion.AtrasadoAutomatico,
                nameof(PrestamoEntity),
                DetalleNotificacionPrestamo.IdTexto(loan),
                DetalleNotificacionPrestamo.Build(
                    loan,
                    "Bloqueo automático por préstamo vencido.",
                    loan.FechaDevolucionEsperada
                )
            ))
            .Concat(newlyBlockedCarnets.Select(carnet => new AuditEntry(
                AuditAccion.Bloquear,
                nameof(UsuarioEntity),
                carnet,
                AutomaticBlockReasons.OverdueLoan
            )))
            .ToList();

    private static NotificacionDto Notification(PrestamoDto loan) =>
        new()
        {
            CarnetUsuario = loan.CarnetUsuario,
            Tipo = nameof(TipoNotificacion.PrestamoAtrasado),
            Titulo = "Cuenta bloqueada por atraso",
            Contenido =
                "Tu préstamo está atrasado. Tu cuenta queda bloqueada para nuevas reservas hasta que devuelvas los equipos. Si necesitas ayuda, contacta con un administrador.",
            Detalle = DetalleNotificacionPrestamo.Build(
                loan,
                "El préstamo no fue devuelto dentro del horario acordado.",
                loan.FechaDevolucionEsperada
            ),
        };
}
