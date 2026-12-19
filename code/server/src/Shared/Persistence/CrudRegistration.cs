using UCB_Hold.Server.Shared.Kernel;

namespace UCB_Hold.Server.Shared.Persistence;

public static class CrudRegistration
{
    public static IServiceCollection AddCrud<TEntity, TDto>(this IServiceCollection services)
        where TEntity : Entity
        where TDto : class =>
        services.AddCrud<TEntity, TDto, Repository<TEntity, TDto>>();

    public static IServiceCollection AddCrud<TEntity, TDto, TRepository>(
        this IServiceCollection services
    )
        where TEntity : Entity
        where TDto : class
        where TRepository : class, IRepository<TEntity, TDto>
    {
        services.AddScoped<IRepository<TEntity, TDto>, TRepository>();
        return services.AddScoped<
            ICrudService<TDto>,
            Service<TEntity, IRepository<TEntity, TDto>, TDto>
        >();
    }
}
