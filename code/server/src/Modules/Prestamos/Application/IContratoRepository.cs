using UCB_Hold.Server.Modules.Prestamos.Domain;
using UCB_Hold.Server.Shared.Kernel;

namespace UCB_Hold.Server.Modules.Prestamos.Application;

public interface IContratoRepository : IRepository<Contrato, ContratoDto>
{
    Task<int?> GetContratoIdDePrestamo(int prestamoId, CancellationToken cancellationToken = default);

    Task<bool> EsDelUsuario(int prestamoId, string carnet, CancellationToken cancellationToken = default);

    Task<bool> DesvincularYEliminar(Prestamo prestamo);
}
