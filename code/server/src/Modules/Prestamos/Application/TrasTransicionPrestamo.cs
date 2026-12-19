using UCB_Hold.Server.Modules.Auditoria.Application;
using UCB_Hold.Server.Modules.Configuracion.Application;
using UCB_Hold.Server.Modules.Prestamos.Domain;
using UCB_Hold.Server.Modules.Usuarios.Application;

namespace UCB_Hold.Server.Modules.Prestamos.Application;

public sealed class TrasTransicionPrestamo
{
    private readonly IPrestamoConsultas _prestamos;
    private readonly IUsuarioConsultas _usuarios;
    private readonly IUsuarioBloqueo _bloqueo;
    private readonly IAuditLogger _audit;
    private readonly NotificacionPrestamoService _notificaciones;
    private readonly AvisoDisponibilidadService _avisos;
    private readonly IConfiguracionProvider _configuracion;

    public TrasTransicionPrestamo(
        IPrestamoConsultas prestamos,
        IUsuarioConsultas usuarios,
        IUsuarioBloqueo bloqueo,
        IAuditLogger audit,
        NotificacionPrestamoService notificaciones,
        AvisoDisponibilidadService avisos,
        IConfiguracionProvider configuracion
    )
    {
        _prestamos = prestamos;
        _usuarios = usuarios;
        _bloqueo = bloqueo;
        _audit = audit;
        _notificaciones = notificaciones;
        _avisos = avisos;
        _configuracion = configuracion;
    }

    public async Task Aplicar(string carnet, EstadoPrestamo state, CancellationToken cancellationToken)
    {
        if (state == EstadoPrestamo.Finalizado)
            await UnblockIfNoOverdueLoans(carnet, cancellationToken);

        if (TransicionPrestamo.LiberaDisponibilidad(state))
            await _avisos.NotifyAvailable(await _configuracion.GetConfiguracion(cancellationToken), cancellationToken);
    }

    private async Task UnblockIfNoOverdueLoans(string carnet, CancellationToken cancellationToken)
    {
        if (await _prestamos.HasAtrasadoPrestamo(carnet, cancellationToken))
            return;

        var blockReason = await _usuarios.GetMotivoBloqueo(carnet, cancellationToken);

        if (!string.Equals(blockReason, AutomaticBlockReasons.OverdueLoan, StringComparison.Ordinal))
            return;

        await _bloqueo.SetBlockedStatus([carnet], false, null, cancellationToken);
        await _audit.LogAsSystem(
            AuditAccion.Desbloquear,
            "Usuario",
            carnet,
            AuditChangeDetail.Build(
                new { Bloqueado = true, MotivoBloqueo = (string?)"Préstamos atrasados" },
                new { Bloqueado = false, MotivoBloqueo = (string?)null }
            )
        );
        await _notificaciones.NotifyAutomaticUnblock(carnet);
    }
}
