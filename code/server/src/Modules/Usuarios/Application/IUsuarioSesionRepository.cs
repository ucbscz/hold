using UCB_Hold.Server.Modules.Usuarios.Domain;

namespace UCB_Hold.Server.Modules.Usuarios.Application;

public interface IUsuarioSesionRepository
{
    Task<(Usuario? Usuario, string? CarreraNombre)> GetByEmailWithCarrera(
        string email,
        CancellationToken cancellationToken = default
    );

    Task<(Usuario? Usuario, string? CarreraNombre)> GetByRefreshTokenWithCarrera(
        string token,
        CancellationToken cancellationToken = default
    );

    Task UpdateRefreshToken(
        string carnet,
        string? token,
        DateTime? expiry,
        CancellationToken cancellationToken = default
    );

    Task<bool> RotateRefreshToken(
        string carnet,
        string currentTokenHash,
        string newTokenHash,
        DateTime expiry,
        CancellationToken cancellationToken = default
    );

    Task RevokeRefreshToken(string tokenHash, CancellationToken cancellationToken = default);
}
