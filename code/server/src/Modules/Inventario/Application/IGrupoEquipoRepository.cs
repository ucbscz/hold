using UCB_Hold.Server.Modules.Inventario.Domain;
using UCB_Hold.Server.Shared.Kernel;

namespace UCB_Hold.Server.Modules.Inventario.Application;

public interface IGrupoEquipoRepository : IRepository<GrupoEquipo, GrupoEquipoDto>
{
    Task<List<GrupoEquipoDto>> Search(string? nombre = null, string? categoria = null);

    Task<List<GrupoEquipoDto>> GetByIds(IReadOnlyList<int> ids, string? categoria = null);

    Task<int?> FindCategoriaIdByNombre(string nombre);

    Task<List<ComponenteDto>> GetComponents(int id, int page, CancellationToken token);
}
