namespace UCB_Hold.Server.Modules.Usuarios.Application;

public interface IUsuarioUnicidadRepository
{
    Task<bool> ExistsByCarnet(string carnet, CancellationToken cancellationToken = default);

    Task<bool> ExistsByEmail(
        string email,
        string? excludeCarnet = null,
        CancellationToken cancellationToken = default
    );

    Task<bool> ExistsByTelefono(
        string telefono,
        string? excludeCarnet = null,
        CancellationToken cancellationToken = default
    );

    Task<string?> GetIdentidadExternaId(string email, CancellationToken cancellationToken = default);
}
