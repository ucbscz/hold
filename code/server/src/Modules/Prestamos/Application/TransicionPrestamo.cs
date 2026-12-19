using UCB_Hold.Server.Modules.Auditoria.Application;
using UCB_Hold.Server.Modules.Prestamos.Application.State;
using UCB_Hold.Server.Modules.Prestamos.Domain;

namespace UCB_Hold.Server.Modules.Prestamos.Application;

public static class TransicionPrestamo
{
    private const int MaxObservacion = 1024;

    private static readonly Dictionary<EstadoPrestamo, AuditAccion> Acciones = new()
    {
        [EstadoPrestamo.Aprobado] = AuditAccion.Aprobar,
        [EstadoPrestamo.Rechazado] = AuditAccion.Rechazar,
        [EstadoPrestamo.Activo] = AuditAccion.Recoger,
        [EstadoPrestamo.Finalizado] = AuditAccion.Devolver,
        [EstadoPrestamo.Cancelado] = AuditAccion.Cancelar,
        [EstadoPrestamo.Atrasado] = AuditAccion.AtrasadoAutomatico,
    };

    public static string? ObservacionInvalida(string? observacion) =>
        observacion?.Length > MaxObservacion
            ? $"La observación no puede superar {MaxObservacion} caracteres"
            : null;

    public static string? Rechazo(Prestamo loan, EstadoPrestamo state, string newStatus, string? observacion)
    {
        if (state == EstadoPrestamo.Rechazado && string.IsNullOrWhiteSpace(observacion))
            return "Indica el motivo del rechazo";

        if (ObservacionInvalida(observacion) is { } error)
            return error;

        if (!PrestamoState.CanTransition(loan.EstadoPrestamo, state))
            return $"Transición '{PrestamoState.ToText(loan.EstadoPrestamo)}' → '{newStatus}' no permitida";

        return state == EstadoPrestamo.Aprobado && loan.FechaPrestamoEsperada <= DateTime.UtcNow
            ? "No se puede aprobar una reserva cuyo horario de inicio ya venció"
            : null;
    }

    public static void Aplicar(Prestamo loan, EstadoPrestamo state, string actor, string? observacion)
    {
        loan.EstadoPrestamo = state;

        if (state == EstadoPrestamo.Aprobado)
            loan.AutorizadoPor = actor;
        if (state == EstadoPrestamo.Activo)
            loan.EntregadoPor = actor;
        if (state == EstadoPrestamo.Rechazado)
            loan.MotivoRechazo = observacion!.Trim();
        if (observacion != null)
            loan.Observacion = observacion;
        if (state == EstadoPrestamo.Finalizado)
            loan.FechaDevolucion = DateTime.UtcNow;
    }

    public static AuditAccion AccionAuditoria(EstadoPrestamo estado) =>
        Acciones.GetValueOrDefault(estado, AuditAccion.Editar);

    public static bool LiberaDisponibilidad(EstadoPrestamo estado) =>
        estado is EstadoPrestamo.Finalizado or EstadoPrestamo.Cancelado or EstadoPrestamo.Rechazado;
}
