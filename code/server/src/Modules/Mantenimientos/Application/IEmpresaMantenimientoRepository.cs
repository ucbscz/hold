using UCB_Hold.Server.Modules.Mantenimientos.Domain;
using UCB_Hold.Server.Shared.Kernel;

namespace UCB_Hold.Server.Modules.Mantenimientos.Application;

public interface IEmpresaMantenimientoRepository : IRepository<EmpresaMantenimiento, EmpresaMantenimientoDto>
{
    Task<int?> FindIdByNombre(string nombre);

    Task<bool> ExistsByNit(string nit, int? excludeId = null);

    Task<bool> Existe(int id, CancellationToken cancellationToken);
}
