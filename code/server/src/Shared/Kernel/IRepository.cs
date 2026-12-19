namespace UCB_Hold.Server.Shared.Kernel;

public interface IRepository<TEntity, TDto>
    where TEntity : Entity
    where TDto : class
{
    Task Add(TEntity entity);

    Task<bool> Update(TEntity entity);

    Task<bool> Delete(int id);

    Task<TDto?> Get(int id);

    Task<List<TDto>> GetAll();

    Task<List<TDto>> GetPage(int page, int pageSize);
}
