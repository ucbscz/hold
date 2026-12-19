using AngleSharp.Dom;
using AngleSharp.Html.Parser;

namespace UCB_Hold.Server.Modules.Inventario.Application;

public static class ProductoHtmlParser
{
    private const int ShortFieldLength = 50;
    private const int LongFieldLength = 200;
    private const string PdfExtension = ".pdf";

    public static GrupoEquipoImportacionDto Parse(string html, Uri source)
    {
        var document = new HtmlParser().ParseDocument(html);
        var product = ProductoJsonLd.Read(document) ?? ProductoEstructurado.Vacio;

        return new GrupoEquipoImportacionDto
        {
            Nombre = Clean(product.Name ?? Meta(document, "og:title") ?? document.Title, ShortFieldLength),
            Modelo = Clean(product.Model, ShortFieldLength),
            Marca = Clean(product.Brand ?? Meta(document, "product:brand"), ShortFieldLength),
            Descripcion = Clean(Description(document, product), LongFieldLength),
            UrlImagen = SecureAbsoluteUrl(product.Image ?? Meta(document, "og:image"), source),
            UrlDataSheet = DataSheet(source),
            UrlOrigen = source.AbsoluteUri,
        };
    }

    private static string? Description(IDocument document, ProductoEstructurado product) =>
        product.Description
        ?? Meta(document, "og:description")
        ?? document.QuerySelector("meta[name='description']")?.GetAttribute("content");

    private static string? Meta(IDocument document, string property) =>
        document.QuerySelector($"meta[property='{property}']")?.GetAttribute("content");

    private static string Clean(string? value, int length)
    {
        var normalized = string.Join(' ', (value ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return normalized.Length <= length ? normalized : normalized[..length].TrimEnd();
    }

    private static string? DataSheet(Uri source) =>
        source.AbsolutePath.EndsWith(PdfExtension, StringComparison.OrdinalIgnoreCase)
            ? Clean(source.AbsoluteUri, LongFieldLength)
            : null;

    private static string? SecureAbsoluteUrl(string? value, Uri source) =>
        !string.IsNullOrWhiteSpace(value)
        && Uri.TryCreate(source, value, out var uri)
        && uri.Scheme == Uri.UriSchemeHttps
        && uri.AbsoluteUri.Length <= LongFieldLength
            ? uri.AbsoluteUri
            : null;
}
