using Microsoft.EntityFrameworkCore;
using UCB_Hold.Server.Modules.Usuarios.Application;
using UCB_Hold.Server.Modules.Usuarios.Domain;
using UCB_Hold.Server.Shared.Persistence;

namespace UCB_Hold.Server.Modules.Usuarios.Infrastructure;

public sealed class UsuarioSesionRepository(ApplicationDbContext dbContext) : IUsuarioSesionRepository
{
    public async Task<(Usuario? Usuario, string? CarreraNombre)> GetByEmailWithCarrera(
        string email,
        CancellationToken cancellationToken = default
    ) => UsuarioAuthProjection.ToUsuario(
        await UsuarioAuthProjection.FirstActive(dbContext, user => user.Email == email, cancellationToken)
    );

    public async Task<(Usuario? Usuario, string? CarreraNombre)> GetByRefreshTokenWithCarrera(
        string token,
        CancellationToken cancellationToken = default
    ) => UsuarioAuthProjection.ToUsuario(
        await UsuarioAuthProjection.FirstActive(dbContext, user => user.RefreshToken == token, cancellationToken)
    );

    public async Task UpdateRefreshToken(
        string carnet,
        string? token,
        DateTime? expiry,
        CancellationToken cancellationToken = default
    )
    {
        var entity = await ActiveUsers().FirstOrDefaultAsync(user => user.Carnet == carnet, cancellationToken);

        if (entity == null)
            return;

        entity.RefreshToken = token;
        entity.RefreshTokenExpiry = expiry;
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> RotateRefreshToken(
        string carnet,
        string currentTokenHash,
        string newTokenHash,
        DateTime expiry,
        CancellationToken cancellationToken = default
    ) =>
        await dbContext.UpdateWhere(
            ActiveUsers().Where(user =>
                user.Carnet == carnet
                && user.RefreshToken == currentTokenHash
                && user.RefreshTokenExpiry >= DateTime.UtcNow
            ),
            update => update
                .SetProperty(user => user.RefreshToken, newTokenHash)
                .SetProperty(user => user.RefreshTokenExpiry, expiry),
            user =>
            {
                user.RefreshToken = newTokenHash;
                user.RefreshTokenExpiry = expiry;
            },
            cancellationToken
        ) == 1;

    public async Task RevokeRefreshToken(string tokenHash, CancellationToken cancellationToken = default)
    {
        var entity = await ActiveUsers().FirstOrDefaultAsync(user => user.RefreshToken == tokenHash, cancellationToken);

        if (entity == null)
            return;

        entity.RefreshToken = null;
        entity.RefreshTokenExpiry = null;
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private IQueryable<Usuario> ActiveUsers() =>
        dbContext.Usuarios.IgnoreQueryFilters().Where(user => !user.EstadoEliminado);
}
