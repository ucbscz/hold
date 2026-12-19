using Ardalis.Result;
using UsuarioEntity = UCB_Hold.Server.Modules.Usuarios.Domain.Usuario;

namespace UCB_Hold.Server.Modules.Usuarios.Application;

public sealed class UsuarioUnicidad(IUsuarioUnicidadRepository usuarios)
{
    public async Task<Result<UsuarioDto>?> ConflictoAlRegistrar(
        UsuarioDto dto,
        UsuarioEntity? deletedUser,
        CancellationToken cancellationToken
    )
    {
        if (deletedUser == null && await usuarios.ExistsByCarnet(dto.Carnet!, cancellationToken))
            return Result<UsuarioDto>.Error("Carnet ya existe");

        if (await usuarios.ExistsByEmail(dto.Email!, deletedUser?.Carnet, cancellationToken))
            return Result<UsuarioDto>.Error(await EmailConflict(dto.Email!, cancellationToken));

        return await ConflictoDeTelefono(dto.Telefono, deletedUser?.Carnet, cancellationToken);
    }

    public async Task<Result<UsuarioDto>?> ConflictoDeTelefono(
        string? telefono,
        string? carnetPropio,
        CancellationToken cancellationToken
    ) =>
        !string.IsNullOrWhiteSpace(telefono)
        && await usuarios.ExistsByTelefono(telefono, carnetPropio, cancellationToken)
            ? Result<UsuarioDto>.Error("Teléfono ya registrado")
            : null;

    private async Task<string> EmailConflict(string email, CancellationToken cancellationToken) =>
        string.IsNullOrWhiteSpace(await usuarios.GetIdentidadExternaId(email, cancellationToken))
            ? "Email ya existe"
            : "El correo ya está registrado. Inicia sesión con tu cuenta institucional";
}
