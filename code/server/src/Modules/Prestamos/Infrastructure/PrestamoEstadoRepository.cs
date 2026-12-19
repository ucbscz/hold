using Microsoft.EntityFrameworkCore;
using PrestamoEntity = UCB_Hold.Server.Modules.Prestamos.Domain.Prestamo;
using UCB_Hold.Server.Modules.Inventario.Domain;
using UCB_Hold.Server.Modules.Prestamos.Application;
using UCB_Hold.Server.Modules.Prestamos.Domain;
using UCB_Hold.Server.Shared.Persistence;

namespace UCB_Hold.Server.Modules.Prestamos.Infrastructure;

public sealed class PrestamoEstadoRepository : IPrestamoEstadoRepository
{
    public const int BatchSize = 200;
    private readonly ApplicationDbContext _dbContext;

    public PrestamoEstadoRepository(ApplicationDbContext dbContext) => _dbContext = dbContext;

    public Task<List<EquipoRetornado>> ApplyEstadoEquipoRetorno(
        int prestamoId,
        IReadOnlyDictionary<int, EstadoEquipo> statesByCode,
        CancellationToken cancellationToken = default
    ) => new RetornoDeEquipos(_dbContext).Apply(prestamoId, statesByCode, cancellationToken);

    public Task<List<PrestamoDto>> GetOverdueLoans(DateTime now, CancellationToken cancellationToken = default) =>
        GetBatch(
            _dbContext.Prestamos.Where(loan =>
                loan.EstadoPrestamo == EstadoPrestamo.Activo
                && loan.FechaDevolucionEsperada < now
                && !loan.EstadoEliminado
            ),
            cancellationToken
        );

    public Task<List<PrestamoDto>> GetExpiredPendingLoans(DateTime now, CancellationToken cancellationToken = default) =>
        GetBatch(
            _dbContext.Prestamos.Where(loan =>
                (
                    loan.EstadoPrestamo == EstadoPrestamo.Pendiente
                    || loan.EstadoPrestamo == EstadoPrestamo.Aprobado
                )
                && loan.FechaPrestamoEsperada < now
                && !loan.EstadoEliminado
            ),
            cancellationToken
        );

    public Task<List<PrestamoDto>> GetLoansDueForReminder(
        DateTime now,
        DateTime reminderDeadline,
        CancellationToken cancellationToken = default
    ) => GetBatch(
        _dbContext.Prestamos.Where(loan =>
            loan.EstadoPrestamo == EstadoPrestamo.Activo
            && loan.FechaDevolucionEsperada > now
            && loan.FechaDevolucionEsperada <= reminderDeadline
            && !loan.RecordatorioEnviado
            && !loan.EstadoEliminado
        ),
        cancellationToken
    );

    public Task MarkAsOverdue(IReadOnlyCollection<int> ids, CancellationToken cancellationToken = default) =>
        UpdateStatus(ids, EstadoPrestamo.Atrasado, cancellationToken);

    public Task MarkAsRejected(IReadOnlyCollection<int> ids, CancellationToken cancellationToken = default) =>
        UpdateStatus(ids, EstadoPrestamo.Rechazado, cancellationToken);

    public async Task MarkReminderSent(
        IReadOnlyCollection<int> ids,
        CancellationToken cancellationToken = default
    )
    {
        if (ids.Count == 0)
            return;

        if (!_dbContext.Database.IsRelational())
        {
            await UpdateTrackedLoans(ids, loan => loan.RecordatorioEnviado = true, cancellationToken);
            return;
        }

        await _dbContext
            .Prestamos.Where(loan => ids.Contains(loan.Id))
            .ExecuteUpdateAsync(
                update => update.SetProperty(loan => loan.RecordatorioEnviado, true),
                cancellationToken
            );
    }

    private async Task UpdateStatus(
        IReadOnlyCollection<int> ids,
        EstadoPrestamo estado,
        CancellationToken cancellationToken
    )
    {
        if (ids.Count == 0)
            return;

        if (!_dbContext.Database.IsRelational())
        {
            await UpdateTrackedLoans(ids, loan => loan.EstadoPrestamo = estado, cancellationToken);
            return;
        }

        await _dbContext
            .Prestamos.Where(loan => ids.Contains(loan.Id))
            .ExecuteUpdateAsync(
                update => update.SetProperty(loan => loan.EstadoPrestamo, estado),
                cancellationToken
            );
    }

    private async Task UpdateTrackedLoans(
        IReadOnlyCollection<int> ids,
        Action<PrestamoEntity> change,
        CancellationToken cancellationToken
    )
    {
        var loans = await _dbContext.Prestamos.Where(loan => ids.Contains(loan.Id)).ToListAsync(cancellationToken);
        loans.ForEach(change);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private Task<List<PrestamoDto>> GetBatch(
        IQueryable<PrestamoEntity> query,
        CancellationToken cancellationToken
    ) => query
        .AsNoTracking()
        .OrderBy(loan => loan.FechaDevolucionEsperada)
        .ThenBy(loan => loan.Id)
        .Take(BatchSize)
        .Select(loan => new PrestamoDto
        {
            Id = loan.Id,
            CarnetUsuario = loan.Carnet ?? string.Empty,
            FechaPrestamoEsperada = loan.FechaPrestamoEsperada,
            FechaDevolucionEsperada = loan.FechaDevolucionEsperada,
            NombreGrupoEquipo = _dbContext
                .DetallesPrestamos.Where(detail => detail.IdPrestamo == loan.Id && !detail.EstadoEliminado)
                .Join(_dbContext.GruposEquipos, detail => detail.IdGrupoEquipo, group => group.Id, (_, group) => group.Nombre)
                .FirstOrDefault(),
        })
        .ToListAsync(cancellationToken);
}
