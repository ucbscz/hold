using UCB_Hold.Server.Modules.Mantenimientos.Domain;
using UCB_Hold.Server.Shared.Kernel;

namespace UCB_Hold.Server.Modules.Mantenimientos.Application;

public interface IMantenimientoRepository : IRepository<Mantenimiento, MantenimientoDto>
{
    Task<bool> HayMantenimientoEnRango(
        IReadOnlyCollection<int> equipoIds,
        DateTime start,
        DateTime end,
        int? excludedMaintenanceId
    );

    Task AddDetalles(IReadOnlyCollection<DetalleMantenimiento> detalles);

    Task ReplaceDetalles(int mantenimientoId, IReadOnlyCollection<DetalleMantenimiento> detalles);

    Task<List<int>> EquiposEnMantenimiento(DateTime now, CancellationToken cancellationToken);
}
