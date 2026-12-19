namespace UCB_Hold.Server.Modules.Inventario.Application;

public interface IProductPageFetcher
{
    Task<PaginaProducto> Fetch(Uri uri, CancellationToken cancellationToken);
}
