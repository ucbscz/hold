using UCB_Hold.Server.Modules.Prestamos.Domain;
using UCB_Hold.Server.Shared.Kernel;

namespace UCB_Hold.Server.Modules.Prestamos.Application;

public interface IPrestamoRepository : IRepository<Prestamo, PrestamoDto>
{
    Task<Prestamo?> FindById(int id, CancellationToken cancellationToken = default);

    Task UpdateTracked(Prestamo entity, CancellationToken cancellationToken = default);
}
