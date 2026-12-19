using System.Globalization;
using System.Text.Json;
using UCB_Hold.Server.Modules.Notificaciones.Application;

namespace UCB_Hold.Server.Modules.Prestamos.Application;

public static class DetalleNotificacionPrestamo
{
    public static int Id(PrestamoDto loan) => loan.Id.GetValueOrDefault();

    public static string IdTexto(PrestamoDto loan) => Id(loan).ToString(CultureInfo.InvariantCulture);

    public static List<int> Ids(IEnumerable<PrestamoDto> loans) => loans.Select(Id).ToList();

    public static string Build(PrestamoDto loan, string motivo, DateTime? fechaRelacionada) =>
        JsonSerializer.Serialize(
            new
            {
                emisor = NotificacionService.SystemEmitter,
                prestamoId = loan.Id,
                carnet = loan.CarnetUsuario,
                producto = loan.NombreGrupoEquipo,
                motivo,
                fecha = fechaRelacionada?.ToString(NotificacionService.DateFormat, CultureInfo.InvariantCulture),
            }
        );
}
