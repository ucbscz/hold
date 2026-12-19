using Microsoft.EntityFrameworkCore;
using UCB_Hold.Server.Modules.Usuarios.Application;
using UCB_Hold.Server.Modules.Usuarios.Domain;
using UCB_Hold.Server.Shared.Persistence;

namespace UCB_Hold.Server.Modules.Usuarios.Infrastructure;

public sealed class CodigoAutenticacionRepository(ApplicationDbContext dbContext) : ICodigoAutenticacionRepository
{
    public async Task Create(CodigoAutenticacion code, CancellationToken cancellationToken)
    {
        await dbContext.DeleteWhere(
            dbContext.CodigosAutenticacion.Where(item => item.Usado || item.Expira <= DateTime.UtcNow),
            cancellationToken
        );
        dbContext.CodigosAutenticacion.Add(code);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public Task<CodigoAutenticacion?> GetActive(string hash, CancellationToken cancellationToken) =>
        Active(hash).AsNoTracking().FirstOrDefaultAsync(cancellationToken);

    public async Task<bool> Consume(string hash, CancellationToken cancellationToken) =>
        await dbContext.UpdateWhere(
            Active(hash),
            update => update.SetProperty(code => code.Usado, true),
            code => code.Usado = true,
            cancellationToken
        ) == 1;

    private IQueryable<CodigoAutenticacion> Active(string hash) =>
        dbContext.CodigosAutenticacion.Where(code =>
            code.Hash == hash && !code.Usado && code.Expira > DateTime.UtcNow
        );
}
