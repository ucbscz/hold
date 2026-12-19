using UCB_Hold.Server.Modules.Usuarios.Application;

namespace UCB_Hold.Server.Modules.Prestamos.Application;

public sealed class NombresUsuario(IUsuarioConsultas usuarios)
{
    public async Task<string> Mostrar(string carnet, CancellationToken cancellationToken)
    {
        var nombre = await usuarios.GetDisplayName(carnet, cancellationToken);
        return string.IsNullOrWhiteSpace(nombre) ? carnet : nombre;
    }
}
