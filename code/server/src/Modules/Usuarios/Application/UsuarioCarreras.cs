using UsuarioEntity = UCB_Hold.Server.Modules.Usuarios.Domain.Usuario;

namespace UCB_Hold.Server.Modules.Usuarios.Application;

public sealed class UsuarioCarreras(ICarreraConsultas carreras, UsuarioMapper mapper)
{
    public async Task Resolve(UsuarioDto dto, CancellationToken cancellationToken)
    {
        if ((dto.IdCarrera ?? 0) > 0 || string.IsNullOrWhiteSpace(dto.CarreraNombre))
            return;

        dto.IdCarrera = await carreras.FindIdByName(dto.CarreraNombre, cancellationToken);
    }

    public Task<string?> Nombre(int idCarrera, CancellationToken cancellationToken) =>
        carreras.GetName(idCarrera, cancellationToken);

    public async Task<UsuarioDto> ToDto(UsuarioEntity user, CancellationToken cancellationToken)
    {
        var dto = mapper.ToDto(user);
        dto.CarreraNombre = await Nombre(user.IdCarrera, cancellationToken);
        return dto;
    }
}
