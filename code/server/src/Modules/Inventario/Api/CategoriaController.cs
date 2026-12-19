using Microsoft.AspNetCore.Mvc;
using UCB_Hold.Server.Modules.Inventario.Application;
using UCB_Hold.Server.Shared.Kernel;
using UCB_Hold.Server.Shared.Web;

namespace UCB_Hold.Server.Modules.Inventario.Api;

[Route("api/categorias")]
public class CategoriaController(ICrudService<CategoriaDto> service) : CrudController<CategoriaDto>(service);
