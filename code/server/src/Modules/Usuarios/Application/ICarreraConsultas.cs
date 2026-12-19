namespace UCB_Hold.Server.Modules.Usuarios.Application;

public interface ICarreraConsultas
{
    Task<int?> FindIdByName(string name, CancellationToken cancellationToken = default);

    Task<string?> GetName(int idCarrera, CancellationToken cancellationToken = default);

    Task<bool> Exists(int idCarrera, CancellationToken cancellationToken = default);

    Task<bool> CodigoEnUso(string codigo, int? excludeId, CancellationToken cancellationToken = default);
}
