using Microsoft.EntityFrameworkCore;
using UCB_Hold.Server.Modules.Prestamos.Application;
using UCB_Hold.Server.Modules.Prestamos.Domain;
using UCB_Hold.Server.Shared.Persistence;
using UCB_Hold.Server.Shared.Configuration;

namespace UCB_Hold.Server.Modules.Prestamos.Infrastructure;

public sealed class PrestamoDisponibilidadRepository : IDisponibilidadEquipos
{
    private readonly ApplicationDbContext _dbContext;
    private readonly TimeZoneInfo _zona;

    public PrestamoDisponibilidadRepository(ApplicationDbContext dbContext, RegionClock clock)
    {
        _dbContext = dbContext;
        _zona = clock.Zona;
    }

    public Task<bool> HasAvailableEquipo(
        int grupoEquipoId,
        DateTime startDate,
        DateTime endDate,
        CancellationToken cancellationToken = default
    ) => HasAvailableEquipos(
        new Dictionary<int, int> { [grupoEquipoId] = 1 },
        startDate,
        endDate,
        cancellationToken
    );

    public async Task<bool> HasAvailableEquipos(
        IReadOnlyDictionary<int, int> requiredByGroup,
        DateTime startDate,
        DateTime endDate,
        CancellationToken cancellationToken = default
    )
    {
        if (requiredByGroup.Values.Any(quantity => quantity <= 0) || endDate <= startDate)
            return false;
        if (requiredByGroup.Count == 0)
            return true;

        var availableByGroup = await EquiposLibres
            .Query(_dbContext, requiredByGroup.Keys.ToArray(), startDate, endDate, _zona)
            .GroupBy(equipment => equipment.IdGrupoEquipo)
            .Select(group => new { group.Key, Count = group.Count() })
            .ToDictionaryAsync(group => group.Key, group => group.Count, cancellationToken);

        return requiredByGroup.All(required =>
            availableByGroup.GetValueOrDefault(required.Key) >= required.Value
        );
    }

    public async Task<bool> AssignEquiposOnApproval(
        int prestamoId,
        string actor,
        CancellationToken cancellationToken = default
    )
    {
        await using var transaction = await TransaccionSerializable.Begin(_dbContext, cancellationToken);

        try
        {
            if (!await TryAssign(prestamoId, actor, cancellationToken))
                return false;

            await transaction.CommitAsync(cancellationToken);

            return true;
        }
        catch (Exception exception) when (TransaccionSerializable.IsSerializationFailure(exception))
        {
            await transaction.RollbackAsync(cancellationToken);
            return false;
        }
    }

    public Task<Dictionary<int, (string Nombre, int MaximoDias)>> GetLoanLimitsByGroups(
        IReadOnlyCollection<int> grupoIds,
        CancellationToken cancellationToken = default
    ) =>
        _dbContext
            .GruposEquipos.AsNoTracking()
            .Where(group => grupoIds.Contains(group.Id))
            .ToDictionaryAsync(
                group => group.Id,
                group => (group.Nombre, group.TiempoMaximoPrestamoDias),
                cancellationToken
            );

    private async Task<bool> TryAssign(int prestamoId, string actor, CancellationToken cancellationToken)
    {
        var loan = await _dbContext.Prestamos.FirstOrDefaultAsync(
            item => item.Id == prestamoId,
            cancellationToken
        );

        if (loan == null || loan.EstadoPrestamo != EstadoPrestamo.Pendiente)
            return false;

        var details = await _dbContext
            .DetallesPrestamos.Where(detail => detail.IdPrestamo == prestamoId && !detail.EstadoEliminado)
            .ToListAsync(cancellationToken);

        if (details.Count == 0 || !await AssignCandidates(loan, details, cancellationToken))
            return false;

        loan.EstadoPrestamo = EstadoPrestamo.Aprobado;
        loan.AutorizadoPor = actor;
        await _dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    private async Task<bool> AssignCandidates(
        Prestamo loan,
        List<DetallePrestamo> details,
        CancellationToken cancellationToken
    )
    {
        var candidatesByGroup = new Dictionary<int, Queue<int>>();

        foreach (var required in details.GroupBy(detail => detail.IdGrupoEquipo))
        {
            var candidateIds = await EquiposLibres
                .Query(_dbContext, [required.Key], loan.FechaPrestamoEsperada, loan.FechaDevolucionEsperada, _zona)
                .OrderBy(equipment => equipment.Id)
                .Select(equipment => equipment.Id)
                .Take(required.Count())
                .ToListAsync(cancellationToken);

            if (candidateIds.Count < required.Count())
                return false;

            candidatesByGroup[required.Key] = new Queue<int>(candidateIds);
        }

        foreach (var detail in details)
            detail.IdEquipo = candidatesByGroup[detail.IdGrupoEquipo].Dequeue();

        return true;
    }
}
