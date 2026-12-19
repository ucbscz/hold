using Ardalis.Result;

namespace UCB_Hold.Server.Shared.Kernel;

public interface IRepository<TEntity, TDto>
    where TEntity : Entity
    where TDto : class
{
    Task<Result<TDto>> Create(TEntity entity);

    Task<Result<TDto>> Update(TEntity entity);

    Task<Result<object>> Delete(int id);

    Task<Result<TDto>> Get(int id);

    Task<Result<List<TDto>>> GetAll();

    Task<Result<List<TDto>>> GetPage(int page, int pageSize);
}
