using Microsoft.EntityFrameworkCore;
using Npgsql;
using UCB_Hold.Server.Modules.Prestamos.Application;
using UCB_Hold.Server.Modules.Prestamos.Domain;
using UCB_Hold.Server.Shared.Persistence;

namespace UCB_Hold.Server.Modules.Prestamos.Infrastructure;

public sealed class ReservaPrestamoRepository(ApplicationDbContext dbContext) : IReservaPrestamoRepository
{
    public async Task<ConflictoReserva?> Atomicamente(
        Func<Task<bool>> trabajo,
        CancellationToken cancellationToken
    )
    {
        await using var transaction = await TransaccionSerializable.Begin(dbContext, cancellationToken);

        try
        {
            if (await trabajo())
                await transaction.CommitAsync(cancellationToken);
            else
                await transaction.RollbackAsync(cancellationToken);

            return null;
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync(cancellationToken);
            return ConflictoReserva.DisponibilidadCambiada;
        }
        catch (PostgresException exception)
            when (exception.SqlState == PostgresErrorCodes.SerializationFailure)
        {
            await transaction.RollbackAsync(cancellationToken);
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
}
