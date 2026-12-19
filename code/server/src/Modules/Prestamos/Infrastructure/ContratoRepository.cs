using Microsoft.EntityFrameworkCore;
using ContratoEntity = UCB_Hold.Server.Modules.Prestamos.Domain.Contrato;
using PrestamoEntity = UCB_Hold.Server.Modules.Prestamos.Domain.Prestamo;
using UCB_Hold.Server.Modules.Prestamos.Application;
using UCB_Hold.Server.Shared.Kernel;
using UCB_Hold.Server.Shared.Persistence;

namespace UCB_Hold.Server.Modules.Prestamos.Infrastructure;

public class ContratoRepository : Repository<ContratoEntity, ContratoDto>, IContratoRepository
{
    public ContratoRepository(ApplicationDbContext dbContext, IMapper<ContratoEntity, ContratoDto> mapper)
        : base(dbContext, mapper) { }

    public Task<int?> GetContratoIdDePrestamo(int prestamoId, CancellationToken cancellationToken = default) =>
        DbContext
            .Prestamos.AsNoTracking()
            .Where(loan => loan.Id == prestamoId)
            .Select(loan => loan.IdContrato)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<bool> EsDelUsuario(int prestamoId, string carnet, CancellationToken cancellationToken = default) =>
        DbContext.Prestamos.AsNoTracking().AnyAsync(
            loan => loan.Id == prestamoId && loan.Carnet == carnet,
            cancellationToken
        );

    public async Task<bool> DesvincularYEliminar(PrestamoEntity prestamo)
    {
        var contract = await DbContext.Contratos.FirstOrDefaultAsync(contract => contract.Id == prestamo.IdContrato);

        if (contract == null)
            return false;

        DbContext.Contratos.Remove(contract);
        prestamo.IdContrato = null;
        DbContext.Prestamos.Update(prestamo);
        await DbContext.SaveChangesAsync();
        return true;
    }
}
