using UCB_Hold.Server.Modules.Prestamos.Domain;

namespace UCB_Hold.Server.Modules.Prestamos.Application;

public enum ConflictoReserva
{
    DisponibilidadCambiada,
    Serializacion,
}

public interface IReservaPrestamoRepository
{
    Task<ConflictoReserva?> Atomicamente(
        Func<Task<bool>> trabajo,
        Func<int> prestamoCreado,
        CancellationToken cancellationToken
    );

    Task Registrar(
        Prestamo prestamo,
        IReadOnlyCollection<int> groupIds,
        CancellationToken cancellationToken
    );

    Task AdjuntarContrato(
        Prestamo prestamo,
        string contratoProtegido,
        CancellationToken cancellationToken
    );
}
