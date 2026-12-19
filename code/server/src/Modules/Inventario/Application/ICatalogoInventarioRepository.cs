using UCB_Hold.Server.Modules.Inventario.Domain;
using UCB_Hold.Server.Shared.Kernel;

namespace UCB_Hold.Server.Modules.Inventario.Application;

public interface ICatalogoInventarioRepository<TEntity> : IRepository<TEntity, CatalogoInventarioDto>
    where TEntity : Entity, ICatalogoInventario
{
    Task<bool> NombreEnUso(int id, string nombre);

    Task<bool> Asignado(int id);
}
