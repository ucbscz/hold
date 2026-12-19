using System.Globalization;
using PrestamoEntity = UCB_Hold.Server.Modules.Prestamos.Domain.Prestamo;
using UCB_Hold.Server.Modules.Prestamos.Application;
using UCB_Hold.Server.Modules.Prestamos.Application.State;
using UCB_Hold.Server.Modules.Usuarios.Domain;

namespace UCB_Hold.Server.Modules.Prestamos.Infrastructure;

internal sealed class PrestamoConUsuario
{
    public required PrestamoEntity Prestamo { get; init; }
    public string? Nombre { get; init; }
    public string? Apellido { get; init; }
    public string? Telefono { get; init; }
    public TipoUsuario? Rol { get; init; }
}

internal sealed class PrestamoFila
{
    public required PrestamoConUsuario Prestamo { get; init; }
    public int? DetalleId { get; init; }
    public int? GrupoEquipoId { get; init; }
    public string? NombreGrupoEquipo { get; init; }
    public int? IdEquipo { get; init; }
    public int? CodigoImt { get; init; }
    public string? CodigoUcb { get; init; }
    public string? NumeroSerial { get; init; }

    public PrestamoDto ToDto(IReadOnlyDictionary<int, UbicacionEquipo> locations)
    {
        var dto = ToPrestamoDto(Prestamo);
        dto.GrupoEquipoId = GrupoEquipoId.HasValue ? [GrupoEquipoId.Value] : [];
        dto.NombreGrupoEquipo = NombreGrupoEquipo;
        dto.CodigoImt = CodigoImt?.ToString(CultureInfo.InvariantCulture);
        dto.CodigoUcb = CodigoUcb;
        dto.NumeroSerial = NumeroSerial;
        (IdEquipo.HasValue ? locations.GetValueOrDefault(IdEquipo.Value) : null)?.ApplyTo(dto);
        return dto;
    }

    private static PrestamoDto ToPrestamoDto(PrestamoConUsuario row) =>
        new()
        {
            Id = row.Prestamo.Id,
            CarnetUsuario = row.Prestamo.Carnet,
            NombreUsuario = row.Nombre,
            ApellidoPaternoUsuario = row.Apellido,
            TelefonoUsuario = row.Telefono,
            TipoUsuario = row.Rol?.ToString(),
            EstadoPrestamo = PrestamoState.ToText(row.Prestamo.EstadoPrestamo),
            FechaSolicitud = row.Prestamo.FechaSolicitud,
            FechaPrestamoEsperada = row.Prestamo.FechaPrestamoEsperada,
            FechaPrestamo = row.Prestamo.FechaPrestamo,
            FechaDevolucionEsperada = row.Prestamo.FechaDevolucionEsperada,
            FechaDevolucion = row.Prestamo.FechaDevolucion,
            Observacion = row.Prestamo.Observacion,
            MotivoRechazo = row.Prestamo.MotivoRechazo,
            AutorizadoPor = row.Prestamo.AutorizadoPor,
            EntregadoPor = row.Prestamo.EntregadoPor,
            IdContrato = row.Prestamo.IdContrato,
            DestinoPrestamo = row.Prestamo.DestinoPrestamo,
            IdCarrera = row.Prestamo.IdCarrera,
            NombreMateria = row.Prestamo.NombreMateria,
            Guardado = row.Prestamo.Guardado,
        };
}
