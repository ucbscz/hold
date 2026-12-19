using UCB_Hold.Server.Shared.Web;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UCB_Hold.Server.Modules.Inventario.Application;
using UCB_Hold.Server.Shared.Security;

namespace UCB_Hold.Server.Modules.Inventario.Api;

[Authorize]
[Route("api/grupos")]
public class GrupoEquipoController : ApiController
{
    private readonly GrupoEquipoService _service;
    private readonly GrupoEquipoBusqueda _busqueda;

    public GrupoEquipoController(GrupoEquipoService service, GrupoEquipoBusqueda busqueda)
    {
        _service = service;
        _busqueda = busqueda;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] string? nombre = null,
        [FromQuery] string? categoria = null
    ) =>
        string.IsNullOrWhiteSpace(nombre) && string.IsNullOrWhiteSpace(categoria)
            ? ToResponse(await _service.GetAll())
            : ToResponse(await _busqueda.Search(nombre, categoria));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id) => ToResponse(await _service.Get(id));

    [HttpGet("{id:int}/componentes")]
    public async Task<IActionResult> GetComponents(int id, [FromQuery] int pagina = 1, CancellationToken token = default) =>
        ToResponse(await _service.GetComponents(id, pagina, token));

    [Authorize(Roles = Permisos.Administrador)]
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] GrupoEquipoDto dto)
    {
        var result = await _service.Create(dto);

        return ToCreatedResponse(result, nameof(Get), new { id = result.Value?.Id });
    }

    [Authorize(Roles = Permisos.Administrador)]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] GrupoEquipoDto dto) =>
        ToResponse(await _service.Update(id, dto));

    [Authorize(Roles = Permisos.Administrador)]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id) => ToDeleteResponse(await _service.Delete(id));
}
