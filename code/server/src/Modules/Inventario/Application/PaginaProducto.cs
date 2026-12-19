namespace UCB_Hold.Server.Modules.Inventario.Application;

public sealed record PaginaProducto(string? Html, Uri? Source, string? Error)
{
    public static PaginaProducto Leida(string html, Uri source) => new(html, source, null);

    public static PaginaProducto Fallida(string error) => new(null, null, error);
}
