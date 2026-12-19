using System.Net;
using System.Net.Sockets;
using UCB_Hold.Server.Modules.Inventario.Application;

namespace UCB_Hold.Server.Modules.Inventario.Infrastructure;

public sealed class ProductPageFetcher : IProductPageFetcher
{
    private const string UserAgent = "MetadataPreview/1.0";
    private const string AcceptHtml = "text/html,application/xhtml+xml";
    private const int MaxRedirects = 3;
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(8);
    private static readonly HttpStatusCode[] RedirectCodes =
    [
        HttpStatusCode.Moved,
        HttpStatusCode.Redirect,
        HttpStatusCode.RedirectMethod,
        HttpStatusCode.TemporaryRedirect,
        HttpStatusCode.PermanentRedirect,
    ];

    private readonly HttpClient _client;

    public ProductPageFetcher(HttpClient client) => _client = client;

    public async Task<PaginaProducto> Fetch(Uri uri, CancellationToken cancellationToken)
    {
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(Timeout);
            return await FollowRedirects(uri, timeout.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return PaginaProducto.Fallida("La página tardó demasiado en responder");
        }
        catch (Exception exception) when (exception is HttpRequestException or IOException or SocketException)
        {
            return PaginaProducto.Fallida("No fue posible obtener una vista previa segura");
        }
    }

    private async Task<PaginaProducto> FollowRedirects(Uri uri, CancellationToken cancellationToken)
    {
        var current = uri;

        for (var redirect = 0; redirect <= MaxRedirects; redirect++)
        {
            using var response = await Send(current, cancellationToken);

            if (!RedirectCodes.Contains(response.StatusCode))
                return await ProductPageReader.Read(response, current, cancellationToken);
            if (redirect == MaxRedirects || response.Headers.Location == null)
                return PaginaProducto.Fallida("La URL contiene demasiadas redirecciones");
            if (!UrlImportacion.TryValidate(new Uri(current, response.Headers.Location).AbsoluteUri, out current))
                return PaginaProducto.Fallida("La redirección conduce a una dirección no permitida");
        }

        return PaginaProducto.Fallida("No fue posible importar la página");
    }

    private async Task<HttpResponseMessage> Send(Uri uri, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, uri);
        request.Headers.UserAgent.ParseAdd(UserAgent);
        request.Headers.Accept.ParseAdd(AcceptHtml);
        return await _client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
    }
}
