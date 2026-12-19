using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;
using UCB_Hold.Server.Modules.Prestamos.Application;
using UCB_Hold.Server.Modules.Prestamos.Domain;
using UCB_Hold.Server.Shared.Persistence;

namespace UCB_Hold.Server.Modules.Prestamos.Infrastructure;

public sealed class ReservaPrestamoRepository(ApplicationDbContext dbContext) : IReservaPrestamoRepository
{
    public async Task<ConflictoReserva?> Atomicamente(
        Func<Task<bool>> trabajo,
        Func<int> prestamoCreado,
        CancellationToken cancellationToken
    )
    {
        await using var transaction = await TransaccionSerializable.Begin(dbContext, cancellationToken);

        try
        {
            if (await trabajo())
                await Commit(transaction, cancellationToken);
            else
                await Rollback(transaction, prestamoCreado(), cancellationToken);

            return null;
        }
        catch (DbUpdateException)
        {
            await Rollback(transaction, prestamoCreado(), cancellationToken);
            return ConflictoReserva.DisponibilidadCambiada;
        }
        catch (PostgresException exception)
            when (exception.SqlState == PostgresErrorCodes.SerializationFailure)
        {
            await Rollback(transaction, prestamoCreado(), cancellationToken);
            return ConflictoReserva.Serializacion;
        }
    }

    public async Task Registrar(
        Prestamo prestamo,
        IReadOnlyCollection<int> groupIds,
        CancellationToken cancellationToken
    )
    {
        dbContext.Prestamos.Add(prestamo);
        await dbContext.SaveChangesAsync(cancellationToken);

        dbContext.DetallesPrestamos.AddRange(
            groupIds.Select(groupId => new DetallePrestamo
            {
                IdPrestamo = prestamo.Id,
                IdGrupoEquipo = groupId,
                EstadoEliminado = false,
            })
        );
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task AdjuntarContrato(
        Prestamo prestamo,
        string contratoProtegido,
        CancellationToken cancellationToken
    )
    {
        var contract = new Contrato { ContratoHtml = contratoProtegido };

        await using (await dbContext.RunAsSystemAsync(cancellationToken))
        {
            dbContext.Contratos.Add(contract);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        prestamo.IdContrato = contract.Id;
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static async Task Commit(IDbContextTransaction? transaction, CancellationToken cancellationToken)
    {
        if (transaction != null)
            await transaction.CommitAsync(cancellationToken);
    }

    private async Task Rollback(
        IDbContextTransaction? transaction,
        int prestamoId,
        CancellationToken cancellationToken
    )
    {
        if (transaction != null)
        {
            await transaction.RollbackAsync(cancellationToken);
            return;
        }

        dbContext.DetallesPrestamos.RemoveRange(
            await dbContext.DetallesPrestamos
                .Where(detail => detail.IdPrestamo == prestamoId)
                .ToListAsync(cancellationToken)
        );
        var loan = await dbContext.Prestamos.FirstOrDefaultAsync(item => item.Id == prestamoId, cancellationToken);

        if (loan != null)
            dbContext.Prestamos.Remove(loan);

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
