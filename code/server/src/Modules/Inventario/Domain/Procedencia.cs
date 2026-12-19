using UCB_Hold.Server.Shared.Kernel;

namespace UCB_Hold.Server.Modules.Inventario.Domain;

public class Procedencia : Entity, ICatalogoInventario
{
    public string Nombre { get; set; } = string.Empty;
}
