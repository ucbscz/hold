using UCB_Hold.Server.Shared.Web;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UCB_Hold.Server.Modules.Inventario.Application;
using UCB_Hold.Server.Shared.Security;

namespace UCB_Hold.Server.Modules.Inventario.Api;

[Authorize(Roles = Permisos.Administrador)]
[Route("api/grupos/importar")]
public class GrupoEquipoImportacionController : ApiController
{
    private readonly GrupoEquipoImportacionService _importador;

    public GrupoEquipoImportacionController(GrupoEquipoImportacionService importador) => _importador = importador;

    [HttpPost]
    public async Task<IActionResult> Importar(
        [FromBody] GrupoEquipoImportacionSolicitudDto dto,
        CancellationToken cancellationToken
    ) => ToResponse(await _importador.Preview(dto.Url, cancellationToken));
}
