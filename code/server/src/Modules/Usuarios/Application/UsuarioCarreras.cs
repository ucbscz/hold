using UCB_Hold.Server.Modules.Usuarios.Infrastructure;

namespace UCB_Hold.Server.Modules.Usuarios.Application;

public sealed class UsuarioCarreras
{
    private readonly UsuarioReadRepository _queries;

    public UsuarioCarreras(UsuarioReadRepository queries) => _queries = queries;

    public async Task Resolve(UsuarioDto dto, CancellationToken cancellationToken)
    {
        if ((dto.IdCarrera ?? 0) > 0 || string.IsNullOrWhiteSpace(dto.CarreraNombre))
            return;

        dto.IdCarrera = await _queries.FindCarreraIdByName(dto.CarreraNombre, cancellationToken);
    }

    public Task<string?> Nombre(int idCarrera, CancellationToken cancellationToken) =>
        _queries.GetCarreraName(idCarrera, cancellationToken);
}
