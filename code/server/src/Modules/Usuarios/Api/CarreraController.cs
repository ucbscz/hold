using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UCB_Hold.Server.Modules.Usuarios.Application;
using UCB_Hold.Server.Shared.Kernel;
using UCB_Hold.Server.Shared.Web;

namespace UCB_Hold.Server.Modules.Usuarios.Api;

[Route("api/carreras")]
public class CarreraController(ICrudService<CarreraDto> service) : CrudController<CarreraDto>(service)
{
    [AllowAnonymous]
    public override Task<IActionResult> GetAll() => base.GetAll();
}
