namespace UCB_Hold.Server.Modules.Inventario.Application;

public sealed record ProductoEstructurado(
    string? Name,
    string? Model,
    string? Brand,
    string? Description,
    string? Image
)
{
    public static readonly ProductoEstructurado Vacio = new(null, null, null, null, null);
}
