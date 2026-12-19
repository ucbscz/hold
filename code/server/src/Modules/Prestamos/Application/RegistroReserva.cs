using System.Globalization;
using UCB_Hold.Server.Modules.Auditoria.Application;
using UCB_Hold.Server.Modules.Notificaciones.Application;
using UCB_Hold.Server.Modules.Prestamos.Domain;

namespace UCB_Hold.Server.Modules.Prestamos.Application;

public sealed class RegistroReserva(IAuditLogger audit, INotificador notificaciones, NombresUsuario nombres)
{
    public async Task Registrar(Prestamo prestamo, PrestamoDto creado, CancellationToken cancellationToken)
    {
        var usuario = await nombres.Mostrar(prestamo.Carnet!, cancellationToken);
        var detalle = AuditChangeDetail.BuildCreated(new
        {
            Usuario = usuario,
            CarnetUsuario = prestamo.Carnet,
            Equipos = creado.NombreGrupoEquipo,
            FechaInicio = prestamo.FechaPrestamoEsperada,
            FechaDevolucion = prestamo.FechaDevolucionEsperada,
            prestamo.EstadoPrestamo,
            prestamo.Observacion,
        });

        await audit.Log(
            AuditAccion.Crear,
            nameof(Prestamo),
            prestamo.Id.ToString(CultureInfo.InvariantCulture),
            detalle
        );
        await notificaciones.CreateForAdmins(
            TipoNotificacion.AdminNuevoPrestamo,
            "Nueva reserva",
            $"{usuario} realizó una reserva.",
            usuario
        );
    }
}
