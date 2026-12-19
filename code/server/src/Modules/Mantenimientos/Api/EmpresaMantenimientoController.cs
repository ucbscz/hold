using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UCB_Hold.Server.Modules.Mantenimientos.Application;
using UCB_Hold.Server.Shared.Kernel;
using UCB_Hold.Server.Shared.Security;
using UCB_Hold.Server.Shared.Web;

namespace UCB_Hold.Server.Modules.Mantenimientos.Api;

[Authorize(Roles = Permisos.Administrador)]
[Route("api/empresas")]
public class EmpresaMantenimientoController(ICrudService<EmpresaMantenimientoDto> service)
    : CrudController<EmpresaMantenimientoDto>(service);
