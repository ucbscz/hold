namespace UCB_Hold.Server.Modules.Usuarios.Application;

public interface IUsuarioConsultas
{
    Task<string?> GetDisplayName(string carnet, CancellationToken cancellationToken = default);

    Task<bool> EsAdministradorLaboratorioHabilitado(
        string carnet,
        CancellationToken cancellationToken = default
    );

    Task<List<string>> GetUnblockedCarnets(
        IReadOnlyCollection<string> carnets,
        CancellationToken cancellationToken = default
    );

    Task<bool> ExisteActivo(string carnet, CancellationToken cancellationToken = default);

    Task<bool> EstaBloqueado(string carnet, CancellationToken cancellationToken = default);

    Task<string?> GetMotivoBloqueo(string carnet, CancellationToken cancellationToken = default);
}
