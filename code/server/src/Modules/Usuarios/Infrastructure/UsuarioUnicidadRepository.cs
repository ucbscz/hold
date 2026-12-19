using Microsoft.EntityFrameworkCore;
using UCB_Hold.Server.Modules.Usuarios.Application;
using UCB_Hold.Server.Shared.Persistence;

namespace UCB_Hold.Server.Modules.Usuarios.Infrastructure;

public sealed class UsuarioUnicidadRepository(ApplicationDbContext dbContext) : IUsuarioUnicidadRepository
{
    public Task<bool> ExistsByCarnet(string carnet, CancellationToken cancellationToken = default) =>
        dbContext.Usuarios.IgnoreQueryFilters().AnyAsync(user => user.Carnet == carnet, cancellationToken);

    public Task<bool> ExistsByEmail(
        string email,
        string? excludeCarnet = null,
        CancellationToken cancellationToken = default
    ) => dbContext.Usuarios.IgnoreQueryFilters().AnyAsync(
        user => user.Email == email && user.Carnet != excludeCarnet,
        cancellationToken
    );

    public Task<bool> ExistsByTelefono(
        string telefono,
        string? excludeCarnet = null,
        CancellationToken cancellationToken = default
    ) => dbContext.Usuarios.IgnoreQueryFilters().AnyAsync(
        user => user.Telefono == telefono && user.Carnet != excludeCarnet,
        cancellationToken
    );

    public Task<string?> GetIdentidadExternaId(string email, CancellationToken cancellationToken = default) =>
        dbContext
            .Usuarios.IgnoreQueryFilters()
            .Where(user => user.Email == email && !user.EstadoEliminado)
            .Select(user => user.IdentidadExternaId)
            .FirstOrDefaultAsync(cancellationToken);
}
