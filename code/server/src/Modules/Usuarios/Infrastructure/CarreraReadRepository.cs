using Microsoft.EntityFrameworkCore;
using UCB_Hold.Server.Modules.Usuarios.Application;
using UCB_Hold.Server.Shared.Persistence;

namespace UCB_Hold.Server.Modules.Usuarios.Infrastructure;

public sealed class CarreraReadRepository(ApplicationDbContext dbContext) : ICarreraConsultas
{
    public Task<int?> FindIdByName(string name, CancellationToken cancellationToken = default) =>
        dbContext
            .Carreras.AsNoTracking()
            .Where(career => career.Nombre == name && !career.EstadoEliminado)
            .Select(career => (int?)career.Id)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<string?> GetName(int idCarrera, CancellationToken cancellationToken = default) =>
        dbContext
            .Carreras.AsNoTracking()
            .Where(career => career.Id == idCarrera)
            .Select(career => career.Nombre)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<bool> Exists(int idCarrera, CancellationToken cancellationToken = default) =>
        dbContext.Carreras.AnyAsync(
            career => career.Id == idCarrera && !career.EstadoEliminado,
            cancellationToken
        );

    public Task<bool> CodigoEnUso(string codigo, int? excludeId, CancellationToken cancellationToken = default) =>
        dbContext.Carreras.AsNoTracking().AnyAsync(
            career => career.Codigo == codigo && career.Id != excludeId,
            cancellationToken
        );
}
