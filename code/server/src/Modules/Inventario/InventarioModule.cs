using FluentValidation;
using UCB_Hold.Server.Modules.Auditoria.Application;
using UCB_Hold.Server.Modules.Inventario.Application;
using UCB_Hold.Server.Modules.Inventario.Domain;
using UCB_Hold.Server.Modules.Inventario.Infrastructure;
using UCB_Hold.Server.Shared.Kernel;
using UCB_Hold.Server.Shared.Persistence;
using UCB_Hold.Server.Shared.Search;

namespace UCB_Hold.Server.Modules.Inventario;

public static class InventarioModule
{
    public static IServiceCollection AddInventarioModule(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        services.AddSingleton<EquipmentLabels>();
        services.AddInventoryCatalogs();

        AddRepositories(services);
        AddServices(services);
        AddMappers(services);
        AddValidators(services);

        if (ElasticsearchSettings.IsConfigured(configuration))
            services.AddHostedService<SearchReindexer>();
        return services;
    }

    private static void AddRepositories(IServiceCollection services)
    {
        services.AddScoped<IAuditEntityNames, InventarioAuditNames>();
        services.AddScoped<IReferenciasInventario, ReferenciasInventario>();
        services.AddScoped<EquipoRepository>();
        services.AddScoped<IEquipoRepository>(sp => sp.GetRequiredService<EquipoRepository>());
        services.AddScoped<IEquipoConsultas, EquipoConsultas>();
        services.AddScoped<IGrupoEquipoRepository, GrupoEquipoRepository>();
        services.AddScoped<IGaveteroRepository, GaveteroRepository>();
        services.AddScoped<IComentarioEquipoRepository, ComentarioEquipoRepository>();
        services.AddCrud<Categoria, CategoriaDto>();
        services.AddCrud<Mueble, MuebleDto>();
        services.AddCrud<Accesorio, AccesorioDto, AccesorioRepository>();
        services.AddCrud<Componente, ComponenteDto, ComponenteRepository>();
        services
            .AddHttpClient<IProductPageFetcher, ProductPageFetcher>()
            .ConfigurePrimaryHttpMessageHandler(PublicAddressConnector.CreateHandler);
    }

    private static void AddServices(IServiceCollection services)
    {
        services.AddScoped<EquipoService>();
        services.AddScoped<GrupoEquipoService>();
        services.AddScoped<GrupoEquipoBusqueda>();
        services.AddScoped<GrupoEquipoImportacionService>();
        services.AddScoped<GaveteroService>();
        services.AddScoped<ComentarioEquipoService>();
        services.AddScoped<IEstadoEquiposPorMantenimiento, EstadoEquiposPorMantenimiento>();
    }

    private static void AddMappers(IServiceCollection services)
    {
        services.AddMapper<Equipo, EquipoDto, EquipoMapper>();
        services.AddMapper<Categoria, CategoriaDto, CategoriaMapper>();
        services.AddMapper<GrupoEquipo, GrupoEquipoDto, GrupoEquipoMapper>();
        services.AddMapper<Gavetero, GaveteroDto, GaveteroMapper>();
        services.AddMapper<Mueble, MuebleDto, MuebleMapper>();
        services.AddMapper<Accesorio, AccesorioDto, AccesorioMapper>();
        services.AddMapper<Componente, ComponenteDto, ComponenteMapper>();
    }

    private static void AddValidators(IServiceCollection services)
    {
        services.AddScoped<IValidator<AccesorioDto>, AccesorioValidator>();
        services.AddScoped<IValidator<CategoriaDto>, CategoriaValidator>();
        services.AddScoped<IValidator<ComponenteDto>, ComponenteValidator>();
        services.AddScoped<IValidator<EquipoDto>, EquipoValidator>();
        services.AddScoped<IValidator<GaveteroDto>, GaveteroValidator>();
        services.AddScoped<IValidator<GrupoEquipoDto>, GrupoEquipoValidator>();
        services.AddScoped<IValidator<MuebleDto>, MuebleValidator>();
    }
}
