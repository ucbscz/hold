using UCB_Hold.Server.Modules.Usuarios.Application;

namespace UCB_Hold.Server.Modules.Configuracion.Application;

public sealed class ResponsablesConfiguracion
{
    private const int MaxTerminos = 8;
    private const int MaxResultados = 30;

    private readonly IUsuariosHabilitados _usuarios;

    public ResponsablesConfiguracion(IUsuariosHabilitados usuarios) => _usuarios = usuarios;

    public async Task<ResponsableConfiguracionDto?> Find(
        string? carnet,
        CancellationToken cancellationToken
    )
    {
        var usuario = carnet == null
            ? await _usuarios.FirstAdministradorHabilitado(cancellationToken)
            : await _usuarios.FindHabilitado(carnet, cancellationToken);
        return usuario == null ? null : ToDto(usuario);
    }

    public async Task<List<ResponsableConfiguracionDto>> Buscar(
        string? buscar,
        CancellationToken cancellationToken
    )
    {
        var terminos = (buscar ?? string.Empty).Trim().ToLowerInvariant()
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Take(MaxTerminos)
            .ToList();
        var usuarios = await _usuarios.BuscarHabilitados(terminos, MaxResultados, cancellationToken);
        return usuarios.Select(ToDto).ToList();
    }

    private static ResponsableConfiguracionDto ToDto(UsuarioNombre usuario) =>
        new(usuario.Carnet, NombreCompleto(usuario));

    private static string NombreCompleto(UsuarioNombre usuario) =>
        string.Join(" ", new[] { usuario.Nombre, usuario.ApellidoPaterno, usuario.ApellidoMaterno }
            .Where(nombre => !string.IsNullOrWhiteSpace(nombre)).Select(nombre => nombre.Trim()));
}
