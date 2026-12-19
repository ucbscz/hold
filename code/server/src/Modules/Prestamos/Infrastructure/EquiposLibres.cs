using UCB_Hold.Server.Modules.Inventario.Domain;
using UCB_Hold.Server.Modules.Mantenimientos.Domain;
using UCB_Hold.Server.Modules.Prestamos.Domain;
using UCB_Hold.Server.Shared.Persistence;

namespace UCB_Hold.Server.Modules.Prestamos.Infrastructure;

internal static class EquiposLibres
{
    public static IQueryable<Equipo> Query(
        ApplicationDbContext dbContext,
        int[] grupoEquipoIds,
        DateTime startDate,
        DateTime endDate
    )
    {
        var prestados = DetallesPrestados(dbContext, startDate, endDate);
        var enMantenimiento = DetallesEnMantenimiento(dbContext, startDate, endDate);

        return dbContext.Equipos.Where(equipment =>
            grupoEquipoIds.Contains(equipment.IdGrupoEquipo)
            && !equipment.EstadoEliminado
            && equipment.EstadoEquipo == EstadoEquipo.Operativo
            && !prestados.Any(detail => detail.IdEquipo == equipment.Id)
            && !enMantenimiento.Any(detail => detail.IdEquipo == equipment.Id)
        );
    }

    private static IQueryable<DetallePrestamo> DetallesPrestados(
        ApplicationDbContext dbContext,
        DateTime startDate,
        DateTime endDate
    ) =>
        dbContext
            .DetallesPrestamos.Join(
                dbContext.Prestamos,
                detail => detail.IdPrestamo,
                loan => loan.Id,
                (detail, loan) => new { Detail = detail, Loan = loan }
            )
            .Where(activeLoan =>
                EstadosDeOcupacion.Bloqueantes.Contains(activeLoan.Loan.EstadoPrestamo)
                && activeLoan.Loan.FechaPrestamoEsperada < endDate
                && activeLoan.Loan.FechaDevolucionEsperada > startDate
            )
            .Select(activeLoan => activeLoan.Detail);

    private static IQueryable<DetalleMantenimiento> DetallesEnMantenimiento(
        ApplicationDbContext dbContext,
        DateTime startDate,
        DateTime endDate
    ) =>
        dbContext
            .DetallesMantenimientos.Join(
                dbContext.Mantenimientos,
                detail => detail.IdMantenimiento,
                maintenance => maintenance.Id,
                (detail, maintenance) => new { Detail = detail, Maintenance = maintenance }
            )
            .Where(activeMaintenance =>
                activeMaintenance.Maintenance.FechaMantenimiento < endDate
                && activeMaintenance.Maintenance.FechaFinalMantenimiento > startDate
            )
            .Select(activeMaintenance => activeMaintenance.Detail);
}
