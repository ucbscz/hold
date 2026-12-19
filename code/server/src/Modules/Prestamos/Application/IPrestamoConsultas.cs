using UCB_Hold.Server.Modules.Prestamos.Domain;

namespace UCB_Hold.Server.Modules.Prestamos.Application;

public interface IPrestamoConsultas
{
    Task<PrestamoDto?> Get(int id, CancellationToken cancellationToken = default);

    Task<PrestamoDto?> GetAuthorized(
        int id,
        string carnet,
        bool isAdmin,
        CancellationToken cancellationToken = default
    );

    Task<List<PrestamoDto>> GetHistoryWithDetails(
        string? carnetUsuario,
        EstadoPrestamo? estado,
        int page,
        int pageSize,
        bool? guardado,
        CancellationToken cancellationToken = default
    );

    Task<List<ContractEquipmentData>> GetContractEquipment(
        int prestamoId,
        CancellationToken cancellationToken = default
    );

    Task<bool> HasAtrasadoPrestamo(string carnet, CancellationToken cancellationToken = default);
}
