using System.Globalization;
using UCB_Hold.Server.Modules.Inventario.Application;
using UCB_Hold.Server.Modules.Mantenimientos.Application;
using UCB_Hold.Server.Modules.Mantenimientos.Domain;

namespace UCB_Hold.Server.Modules.Mantenimientos.Infrastructure;

internal sealed class MantenimientoFila
{
    public required Mantenimiento Mantenimiento { get; init; }
    public string? NombreEmpresa { get; init; }
    public string? TipoMantenimiento { get; init; }
    public int? IdEquipo { get; init; }
    public string? DescripcionEquipo { get; init; }

    public MantenimientoDto ToDto(IReadOnlyDictionary<int, EquipoResumen> equipos)
    {
        var equipo = IdEquipo is int id ? equipos.GetValueOrDefault(id) : null;

        return new MantenimientoDto
        {
            Id = Mantenimiento.Id,
            IdEmpresa = Mantenimiento.IdEmpresa,
            NombreEmpresaMantenimiento = NombreEmpresa,
            FechaMantenimiento = Mantenimiento.FechaMantenimiento,
            FechaFinalMantenimiento = Mantenimiento.FechaFinalMantenimiento,
            Costo = Mantenimiento.Costo,
            Descripcion = Mantenimiento.Descripcion,
            TipoMantenimiento = TipoMantenimiento,
            CodigoImtEquipo = equipo?.CodigoImt.ToString(CultureInfo.InvariantCulture),
            NombreGrupoEquipo = equipo?.NombreGrupo,
            DescripcionEquipo = DescripcionEquipo,
        };
    }
}
