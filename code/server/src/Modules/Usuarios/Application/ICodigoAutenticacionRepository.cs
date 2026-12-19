using UCB_Hold.Server.Modules.Usuarios.Domain;

namespace UCB_Hold.Server.Modules.Usuarios.Application;

public interface ICodigoAutenticacionRepository
{
    Task Create(CodigoAutenticacion code, CancellationToken cancellationToken);

    Task<CodigoAutenticacion?> GetActive(string hash, CancellationToken cancellationToken);

    Task<bool> Consume(string hash, CancellationToken cancellationToken);
}
