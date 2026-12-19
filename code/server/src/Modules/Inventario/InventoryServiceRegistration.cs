using FluentValidation;
using UCB_Hold.Server.Modules.Inventario.Application;
using UCB_Hold.Server.Modules.Inventario.Domain;
using UCB_Hold.Server.Modules.Inventario.Infrastructure;
using UCB_Hold.Server.Shared.Kernel;

namespace UCB_Hold.Server.Modules.Inventario;

public static class InventoryServiceRegistration
{
    public static IServiceCollection AddInventoryCatalogs(this IServiceCollection services)
    {
        AddCatalog<Ambiente, AmbienteMapper>(services, CatalogosInventario.Ambientes);
        AddCatalog<Procedencia, ProcedenciaMapper>(services, CatalogosInventario.Procedencias);
        return services.AddScoped<IValidator<CatalogoInventarioDto>, CatalogoInventarioValidator>();
    }

    private static void AddCatalog<TEntity, TMapper>(IServiceCollection services, string key)
        where TEntity : Entity, ICatalogoInventario
        where TMapper : class, IMapper<TEntity, CatalogoInventarioDto>
    {
        services.AddScoped<IMapper<TEntity, CatalogoInventarioDto>, TMapper>();
        services.AddScoped<ICatalogoInventarioRepository<TEntity>, CatalogoInventarioRepository<TEntity>>();
        services.AddKeyedScoped<ICrudService<CatalogoInventarioDto>, CatalogoInventarioService<TEntity>>(key);
    }
}
