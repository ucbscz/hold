using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using PrestamoEntity = UCB_Hold.Server.Modules.Prestamos.Domain.Prestamo;
using UCB_Hold.Server.Modules.Prestamos.Domain;
using UCB_Hold.Server.Modules.Usuarios.Domain;
using UCB_Hold.Server.Shared.Persistence;

namespace UCB_Hold.Server.Modules.Prestamos.Infrastructure;

internal static class PrestamoOrden
{
    private static Expression<Func<PrestamoConRol, int>> PrioridadPendiente =>
        item => item.Prestamo.EstadoPrestamo == EstadoPrestamo.Pendiente ? 0 : 1;

    private static Expression<Func<PrestamoConRol, int>> PrioridadCerrado =>
        item => item.Prestamo.EstadoPrestamo == EstadoPrestamo.Finalizado
            || item.Prestamo.EstadoPrestamo == EstadoPrestamo.Cancelado
            || item.Prestamo.EstadoPrestamo == EstadoPrestamo.Rechazado
                ? 1
                : 0;

    private static Expression<Func<PrestamoConRol, int>> PrioridadRol =>
        item => item.Rol == TipoUsuario.Administrador ? 0
            : item.Rol == TipoUsuario.Administrador_Laboratorio ? 1
            : item.Rol == TipoUsuario.Docente ? 2
            : item.Rol == TipoUsuario.Administrativo ? 3
            : 4;

    public static IQueryable<int> Ids(ApplicationDbContext dbContext, IQueryable<PrestamoEntity> query) =>
        ConRol(dbContext, query)
            .OrderBy(PrioridadPendiente)
            .ThenBy(PrioridadCerrado)
            .ThenBy(PrioridadRol)
            .ThenByDescending(item => item.Prestamo.FechaSolicitud)
            .ThenByDescending(item => item.Prestamo.Id)
            .Select(item => item.Prestamo.Id);

    private static IQueryable<PrestamoConRol> ConRol(
        ApplicationDbContext dbContext,
        IQueryable<PrestamoEntity> query
    ) =>
        from loan in query
        join user in dbContext.Usuarios.AsNoTracking().IgnoreQueryFilters()
            on loan.Carnet equals user.Carnet
            into userJoin
        from user in userJoin.DefaultIfEmpty()
        select new PrestamoConRol { Prestamo = loan, Rol = user != null ? (TipoUsuario?)user.Rol : null };

    private sealed class PrestamoConRol
    {
        public required PrestamoEntity Prestamo { get; init; }
        public TipoUsuario? Rol { get; init; }
    }
}
