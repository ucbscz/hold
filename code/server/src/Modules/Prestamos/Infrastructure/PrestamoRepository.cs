using Ardalis.Result;
using Microsoft.EntityFrameworkCore;
using PrestamoEntity = UCB_Hold.Server.Modules.Prestamos.Domain.Prestamo;
using UCB_Hold.Server.Modules.Prestamos.Application;
using UCB_Hold.Server.Modules.Prestamos.Domain;
using UCB_Hold.Server.Shared.Kernel;
using UCB_Hold.Server.Shared.Persistence;

namespace UCB_Hold.Server.Modules.Prestamos.Infrastructure;

public class PrestamoRepository : Repository<PrestamoEntity, PrestamoDto>, IPrestamoRepository
{
    private readonly PrestamoReadRepository _queries;

    public PrestamoRepository(
        ApplicationDbContext dbContext,
        IMapper<PrestamoEntity, PrestamoDto> mapper,
        PrestamoReadRepository queries
    )
        : base(dbContext, mapper) => _queries = queries;

    public override Task<Result<List<PrestamoDto>>> GetAll() => _queries.GetAll();

    public override Task<Result<PrestamoDto>> Get(int id) => _queries.Get(id);

    protected override Task CascadeDelete(PrestamoEntity loan) =>
        CascadeLeaf<DetallePrestamo>(detail => detail.IdPrestamo == loan.Id);

    public Task<PrestamoEntity?> FindById(int id, CancellationToken cancellationToken = default) =>
        DbContext.Prestamos.FirstOrDefaultAsync(loan => loan.Id == id, cancellationToken);

    public async Task UpdateTracked(PrestamoEntity entity, CancellationToken cancellationToken = default)
    {
        DbContext.Prestamos.Update(entity);
        await DbContext.SaveChangesAsync(cancellationToken);
    }
}
