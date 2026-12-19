using Ardalis.Result;
using UCB_Hold.Server.Modules.Usuarios.Domain;
using UCB_Hold.Server.Shared.Kernel;

namespace UCB_Hold.Server.Modules.Usuarios.Application;

public interface IUsuarioRepository : IRepository<Usuario, UsuarioDto>
{
    Task<Result<List<UsuarioDto>>> GetPage(int page, int pageSize, CancellationToken cancellationToken = default);

    Task<Usuario?> GetByCarnet(string carnet, CancellationToken cancellationToken = default);

    Task<Usuario?> GetTrackedByCarnet(string carnet, CancellationToken cancellationToken = default);

    Task<Usuario?> GetDeletedByCarnet(string carnet, CancellationToken cancellationToken = default);

    Task<Result<object>> Delete(string carnet, CancellationToken cancellationToken = default);

    Task UpdateEntity(Usuario entity, bool saveChanges = true, CancellationToken cancellationToken = default);

    Task SaveChanges(CancellationToken cancellationToken = default);
}
