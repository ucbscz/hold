using Ardalis.Result;
using UsuarioEntity = UCB_Hold.Server.Modules.Usuarios.Domain.Usuario;
using UCB_Hold.Server.Modules.Usuarios.Infrastructure;

namespace UCB_Hold.Server.Modules.Usuarios.Application;

public sealed class UsuarioUnicidad
{
    private readonly UsuarioReadRepository _queries;
    private readonly UsuarioAuthRepository _authRepository;

    public UsuarioUnicidad(UsuarioReadRepository queries, UsuarioAuthRepository authRepository)
    {
        _queries = queries;
        _authRepository = authRepository;
    }

    public async Task<Result<UsuarioDto>?> ConflictoAlRegistrar(
        UsuarioDto dto,
        UsuarioEntity? deletedUser,
        CancellationToken cancellationToken
    )
    {
        if (deletedUser == null && await _queries.ExistsByCarnet(dto.Carnet!, cancellationToken))
            return Result<UsuarioDto>.Error("Carnet ya existe");

        if (await _queries.ExistsByEmail(dto.Email!, deletedUser?.Carnet, cancellationToken))
            return Result<UsuarioDto>.Error(await EmailConflict(dto.Email!, cancellationToken));

        return await ConflictoDeTelefono(dto.Telefono, deletedUser?.Carnet, cancellationToken);
    }

    public async Task<Result<UsuarioDto>?> ConflictoDeTelefono(
        string? telefono,
        string? carnetPropio,
        CancellationToken cancellationToken
    ) =>
        !string.IsNullOrWhiteSpace(telefono)
        && await _queries.ExistsByTelefono(telefono, carnetPropio, cancellationToken)
            ? Result<UsuarioDto>.Error("Teléfono ya registrado")
            : null;

    private async Task<string> EmailConflict(string email, CancellationToken cancellationToken)
    {
        var existing = await _authRepository.GetTrackedByEmail(email, cancellationToken);
        return string.IsNullOrWhiteSpace(existing?.IdentidadExternaId)
            ? "Email ya existe"
            : "El correo ya está registrado. Inicia sesión con tu cuenta institucional";
    }
}
