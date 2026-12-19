using UCB_Hold.Server.Modules.Usuarios.Domain;

namespace UCB_Hold.Server.Modules.Usuarios.Application;

public interface IUsuarioCuentaRepository
{
    Task<Usuario?> GetTrackedByEmail(string email, CancellationToken cancellationToken = default);

    Task Save(Usuario user, CancellationToken cancellationToken = default);

    Task<bool> ConfirmEmail(string tokenHash, CancellationToken cancellationToken = default);
}
