using UCB_Hold.Server.Modules.Auditoria.Application;
using UCB_Hold.Server.Modules.Prestamos.Domain;

namespace UCB_Hold.Server.Modules.Prestamos.Application;

public static class TransicionPrestamo
{
    private static readonly Dictionary<EstadoPrestamo, AuditAccion> Acciones = new()
    {
        [EstadoPrestamo.Aprobado] = AuditAccion.Aprobar,
        [EstadoPrestamo.Rechazado] = AuditAccion.Rechazar,
        [EstadoPrestamo.Activo] = AuditAccion.Recoger,
        [EstadoPrestamo.Finalizado] = AuditAccion.Devolver,
        [EstadoPrestamo.Cancelado] = AuditAccion.Cancelar,
        [EstadoPrestamo.Atrasado] = AuditAccion.AtrasadoAutomatico,
    };

    public static AuditAccion AccionAuditoria(EstadoPrestamo estado) =>
        Acciones.GetValueOrDefault(estado, AuditAccion.Editar);

    public static bool LiberaDisponibilidad(EstadoPrestamo estado) =>
        estado is EstadoPrestamo.Finalizado or EstadoPrestamo.Cancelado or EstadoPrestamo.Rechazado;
}
