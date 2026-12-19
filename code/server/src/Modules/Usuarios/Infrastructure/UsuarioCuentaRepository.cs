using Microsoft.EntityFrameworkCore;
using UCB_Hold.Server.Modules.Usuarios.Application;
using UCB_Hold.Server.Modules.Usuarios.Domain;
using UCB_Hold.Server.Shared.Persistence;

namespace UCB_Hold.Server.Modules.Usuarios.Infrastructure;

public sealed class UsuarioCuentaRepository(ApplicationDbContext dbContext) : IUsuarioCuentaRepository
{
    public Task<Usuario?> GetTrackedByEmail(string email, CancellationToken cancellationToken = default) =>
        dbContext.Usuarios.IgnoreQueryFilters().FirstOrDefaultAsync(
            user => user.Email == email && !user.EstadoEliminado,
            cancellationToken
        );

    public async Task Save(Usuario user, CancellationToken cancellationToken = default)
    {
        dbContext.Usuarios.Update(user);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> ConfirmEmail(string tokenHash, CancellationToken cancellationToken = default) =>
        await dbContext.UpdateWhere(
            dbContext.Usuarios.Where(user =>
                !user.EmailVerificado
                && user.TokenVerificacionHash == tokenHash
                && user.TokenVerificacionExpira > DateTime.UtcNow
            ),
            update => update
                .SetProperty(user => user.EmailVerificado, true)
                .SetProperty(user => user.TokenVerificacionHash, (string?)null)
                .SetProperty(user => user.TokenVerificacionExpira, (DateTime?)null),
            user => user.MarcarCorreoVerificado(),
            cancellationToken
        ) == 1;
}
