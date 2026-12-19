using Microsoft.EntityFrameworkCore;
using PrestamoEntity = UCB_Hold.Server.Modules.Prestamos.Domain.Prestamo;
using UCB_Hold.Server.Modules.Prestamos.Application;
using UCB_Hold.Server.Modules.Usuarios.Domain;
using UCB_Hold.Server.Shared.Persistence;

namespace UCB_Hold.Server.Modules.Prestamos.Infrastructure;

internal sealed class PrestamoListado
{
    private readonly ApplicationDbContext _dbContext;
    private readonly UbicacionesEquipo _ubicaciones;

    public PrestamoListado(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
        _ubicaciones = new UbicacionesEquipo(dbContext);
    }

    public async Task<List<PrestamoDto>> Load(
        IQueryable<PrestamoEntity> source,
        CancellationToken cancellationToken
    )
    {
        var rows = (await Filas(source).ToListAsync(cancellationToken))
            .OrderBy(row => row.DetalleId)
            .ToList();
        var locations = await _ubicaciones.Find(
            rows.Select(row => row.IdEquipo).OfType<int>().Distinct().ToList(),
            cancellationToken
        );

        return rows.ConvertAll(row => row.ToDto(locations));
    }

    private IQueryable<PrestamoConUsuario> ConUsuario(IQueryable<PrestamoEntity> source) =>
        from prestamo in source
        join usuario in _dbContext.Usuarios.AsNoTracking().IgnoreQueryFilters()
            on prestamo.Carnet equals usuario.Carnet
            into usuarioJoin
        from usuario in usuarioJoin.DefaultIfEmpty()
        select new PrestamoConUsuario
        {
            Prestamo = prestamo,
            Nombre = usuario != null ? usuario.Nombre : null,
            Apellido = usuario != null ? usuario.ApellidoPaterno : null,
            Telefono = usuario != null ? usuario.Telefono : null,
            Rol = usuario != null ? (TipoUsuario?)usuario.Rol : null,
        };

    private IQueryable<PrestamoFila> Filas(IQueryable<PrestamoEntity> source) =>
        from item in ConUsuario(source)
        join detalle in _dbContext
            .DetallesPrestamos.AsNoTracking()
            .IgnoreQueryFilters()
            .Where(detail => !detail.EstadoEliminado)
            on item.Prestamo.Id equals detalle.IdPrestamo
            into detalleJoin
        from detalle in detalleJoin.DefaultIfEmpty()
        join equipo in _dbContext.Equipos.AsNoTracking().IgnoreQueryFilters()
            on detalle.IdEquipo equals equipo.Id
            into equipoJoin
        from equipo in equipoJoin.DefaultIfEmpty()
        join grupo in _dbContext.GruposEquipos.AsNoTracking().IgnoreQueryFilters()
            on detalle.IdGrupoEquipo equals grupo.Id
            into grupoJoin
        from grupo in grupoJoin.DefaultIfEmpty()
        select new PrestamoFila
        {
            Prestamo = item,
            DetalleId = detalle != null ? (int?)detalle.Id : null,
            GrupoEquipoId = detalle != null ? (int?)detalle.IdGrupoEquipo : null,
            NombreGrupoEquipo = grupo != null ? grupo.Nombre : null,
            IdEquipo = equipo != null ? (int?)equipo.Id : null,
            CodigoImt = equipo != null ? (int?)equipo.CodigoImt : null,
            CodigoUcb = equipo != null ? equipo.CodigoUcb : null,
            NumeroSerial = equipo != null ? equipo.NumeroSerial : null,
        };
}
