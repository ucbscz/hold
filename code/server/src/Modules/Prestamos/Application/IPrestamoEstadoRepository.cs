using UCB_Hold.Server.Modules.Inventario.Domain;

namespace UCB_Hold.Server.Modules.Prestamos.Application;

public sealed record EquipoRetornado(int CodigoImt, string? NombreGrupoEquipo, EstadoEquipo EstadoEquipo);

public interface IPrestamoEstadoRepository
{
    Task<List<EquipoRetornado>> ApplyEstadoEquipoRetorno(
        int prestamoId,
        IReadOnlyDictionary<int, EstadoEquipo> statesByCode,
        CancellationToken cancellationToken = default
    );

    Task<List<PrestamoDto>> GetOverdueLoans(DateTime now, CancellationToken cancellationToken = default);

    Task<List<PrestamoDto>> GetExpiredPendingLoans(DateTime now, CancellationToken cancellationToken = default);

    Task<List<PrestamoDto>> GetLoansDueForReminder(
        DateTime now,
        DateTime reminderDeadline,
        CancellationToken cancellationToken = default
    );

    Task MarkAsOverdue(IReadOnlyCollection<int> ids, CancellationToken cancellationToken = default);

    Task MarkAsRejected(IReadOnlyCollection<int> ids, CancellationToken cancellationToken = default);

    Task MarkReminderSent(IReadOnlyCollection<int> ids, CancellationToken cancellationToken = default);
}
