using Microsoft.EntityFrameworkCore;
using UCB_Hold.Server.Modules.Prestamos.Application;
using UCB_Hold.Server.Shared.Persistence;

namespace UCB_Hold.Server.Modules.Prestamos.Infrastructure;

internal sealed record UbicacionEquipo(
    int IdEquipo,
    string? Ambiente,
    string? Administrador,
    string? Gavetero,
    string? Mueble,
    string? UbicacionMueble
)
{
    public void ApplyTo(PrestamoDto dto)
    {
        dto.UbicacionEquipo = Ambiente;
        dto.NombreGavetero = Gavetero;
        dto.NombreMueble = Mueble;
        dto.UbicacionMueble = UbicacionMueble;
        dto.AdministradorAmbiente = Administrador;
    }
}

internal sealed class UbicacionesEquipo(ApplicationDbContext dbContext)
{
    public async Task<Dictionary<int, UbicacionEquipo>> Find(
        List<int> equipmentIds,
        CancellationToken cancellationToken
    ) =>
        equipmentIds.Count == 0
            ? []
            : await Query(equipmentIds).ToDictionaryAsync(location => location.IdEquipo, cancellationToken);

    private IQueryable<UbicacionEquipo> Query(List<int> equipmentIds) =>
        from equipo in dbContext.Equipos.AsNoTracking().IgnoreQueryFilters()
        where equipmentIds.Contains(equipo.Id)
        join gavetero in dbContext.Gaveteros.AsNoTracking().IgnoreQueryFilters()
            on equipo.IdGavetero equals gavetero.Id
            into gaveteroJoin
        from gavetero in gaveteroJoin.DefaultIfEmpty()
        join mueble in dbContext.Muebles.AsNoTracking().IgnoreQueryFilters()
            on gavetero.IdMueble equals mueble.Id
            into muebleJoin
        from mueble in muebleJoin.DefaultIfEmpty()
        join ambiente in dbContext.Ambientes.AsNoTracking().IgnoreQueryFilters()
            on (mueble != null ? mueble.IdAmbiente : null) ?? equipo.IdAmbiente equals ambiente.Id
            into ambienteJoin
        from ambiente in ambienteJoin.DefaultIfEmpty()
        join responsable in dbContext.Usuarios.AsNoTracking().IgnoreQueryFilters()
            on (ambiente != null ? ambiente.CarnetAdministrador : null) equals responsable.Carnet
            into responsableJoin
        from responsable in responsableJoin.DefaultIfEmpty()
        select new UbicacionEquipo(
            equipo.Id,
            ambiente != null ? ambiente.Nombre : null,
            responsable != null
                ? (responsable.Nombre + " " + responsable.ApellidoPaterno + " " + responsable.ApellidoMaterno).Trim()
                : null,
            gavetero != null ? gavetero.Nombre : null,
            mueble != null ? mueble.Nombre : null,
            mueble != null ? mueble.Ubicacion : null
        );
}
