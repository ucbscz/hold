using Microsoft.AspNetCore.Mvc;
using UCB_Hold.Server.Modules.Inventario.Application;
using UCB_Hold.Server.Shared.Kernel;
using UCB_Hold.Server.Shared.Web;

namespace UCB_Hold.Server.Modules.Inventario.Api;

[Route("api/ambientes")]
public sealed class AmbienteController(
    [FromKeyedServices(CatalogosInventario.Ambientes)] ICrudService<CatalogoInventarioDto> service
) : CrudController<CatalogoInventarioDto>(service);
