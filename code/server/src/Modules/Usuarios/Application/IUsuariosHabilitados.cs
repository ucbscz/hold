namespace UCB_Hold.Server.Modules.Usuarios.Application;

public interface IUsuariosHabilitados
{
    Task<UsuarioNombre?> FindHabilitado(string carnet, CancellationToken cancellationToken = default);

    Task<UsuarioNombre?> FirstAdministradorHabilitado(CancellationToken cancellationToken = default);

    Task<List<UsuarioNombre>> BuscarHabilitados(
        IReadOnlyCollection<string> terminos,
        int limite,
        CancellationToken cancellationToken = default
    );
}

public sealed record UsuarioNombre(
    string Carnet,
    string Nombre,
    string ApellidoPaterno,
    string ApellidoMaterno
);
