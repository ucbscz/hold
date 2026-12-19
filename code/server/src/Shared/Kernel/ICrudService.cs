using Ardalis.Result;

namespace UCB_Hold.Server.Shared.Kernel;

public interface ICrudService<TDto>
    where TDto : class
{
    Task<Result<TDto>> Create(TDto dto);

    Task<Result<TDto>> Update(int id, TDto dto);

    Task<Result<object>> Delete(int id);

    Task<Result<TDto>> Get(int id);

    Task<Result<List<TDto>>> GetAll();

    Task<Result<List<TDto>>> GetPage(int page, int pageSize);
}
