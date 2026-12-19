using UCB_Hold.Server.Modules.Inventario.Domain;
using UCB_Hold.Server.Shared.Kernel;

namespace UCB_Hold.Server.Modules.Inventario.Application;

public interface IGaveteroRepository : IRepository<Gavetero, GaveteroDto>
{
    Task<int?> GetMuebleByNombre(string nombreMueble);

    Task<int?> GetMuebleByGavetero(int gaveteroId);

    Task RecalcMuebleCount(int muebleId);

    Task<List<GaveteroDto>> GetByMueble(int muebleId);
}
