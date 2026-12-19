using UCB_Hold.Server.Shared.Web;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UCB_Hold.Server.Modules.Inventario.Application;
using UCB_Hold.Server.Shared.Security;

namespace UCB_Hold.Server.Modules.Inventario.Api;

[Authorize]
[Route("api/grupos/{id:int}/comentarios")]
public class ComentarioEquipoController : ApiController
{
    private readonly ComentarioEquipoService _comentarios;

    public ComentarioEquipoController(ComentarioEquipoService comentarios) => _comentarios = comentarios;

    [HttpGet]
    public async Task<IActionResult> GetComentarios(int id, [FromQuery] string? orden = null) =>
        ToResponse(await _comentarios.GetByGrupo(id, orden, CurrentCarnet, IsAdmin));

    [HttpPost]
    public async Task<IActionResult> CreateComentario(int id, [FromBody] CrearComentarioEquipoDto? dto) =>
        ToResponse(await _comentarios.Create(id, CurrentCarnet, dto));

    [HttpPost("{comentarioId:int}/likes")]
    public async Task<IActionResult> ToggleComentarioLike(int id, int comentarioId) =>
        ToResponse(await _comentarios.ToggleLike(id, comentarioId, CurrentCarnet, IsAdmin));

    [HttpDelete("{comentarioId:int}")]
    public async Task<IActionResult> DeleteComentario(int id, int comentarioId)
    {
        var result = await _comentarios.Delete(id, comentarioId, CurrentCarnet, IsAdmin);

        return result.IsSuccess ? NoContent() : ToResponse(result);
    }

    private bool IsAdmin => User.IsInRole(Permisos.Administrador);
}
