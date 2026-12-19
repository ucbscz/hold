using Ardalis.Result;

namespace UCB_Hold.Server.Modules.Inventario.Application;

public sealed class GrupoEquipoImportacionService
{
    private const string UrlInvalida = "Ingresa una URL HTTPS pública y válida";
    private const string SinDatosDeProducto = "No se encontraron datos de producto reconocibles";

    private readonly IProductPageFetcher _fetcher;

    public GrupoEquipoImportacionService(IProductPageFetcher fetcher) => _fetcher = fetcher;

    public async Task<Result<GrupoEquipoImportacionDto>> Preview(string? url, CancellationToken cancellationToken)
    {
        if (!UrlImportacion.TryValidate(url, out var uri))
            return Result<GrupoEquipoImportacionDto>.Error(UrlInvalida);

        var page = await _fetcher.Fetch(uri, cancellationToken);

        if (page.Error != null)
            return Result<GrupoEquipoImportacionDto>.Error(page.Error);

        var preview = ProductoHtmlParser.Parse(page.Html!, page.Source!);
        return string.IsNullOrWhiteSpace(preview.Nombre)
            ? Result<GrupoEquipoImportacionDto>.Error(SinDatosDeProducto)
            : Result<GrupoEquipoImportacionDto>.Success(preview);
    }
}
