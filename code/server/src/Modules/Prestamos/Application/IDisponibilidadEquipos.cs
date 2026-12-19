namespace UCB_Hold.Server.Modules.Prestamos.Application;

public interface IDisponibilidadEquipos
{
    Task<bool> HasAvailableEquipo(
        int grupoEquipoId,
        DateTime startDate,
        DateTime endDate,
        CancellationToken cancellationToken = default
    );

    Task<bool> HasAvailableEquipos(
        IReadOnlyDictionary<int, int> requiredByGroup,
        DateTime startDate,
        DateTime endDate,
        CancellationToken cancellationToken = default
    );

    Task<bool> AssignEquiposOnApproval(
        int prestamoId,
        string actor,
        CancellationToken cancellationToken = default
    );

    Task<Dictionary<int, (string Nombre, int MaximoDias)>> GetLoanLimitsByGroups(
        IReadOnlyCollection<int> grupoIds,
        CancellationToken cancellationToken = default
    );
}
