using System.Net;
using System.Net.Sockets;
using System.Text;
using FluentAssertions;
using UCB_Hold.Server.Modules.Inventario.Application;
using UCB_Hold.Server.Modules.Inventario.Infrastructure;

namespace UCB_Hold.Tests.Unit.Modules.Inventario;

[TestFixture]
public class ProductPageFetcherTests
{
    private static readonly Uri Start = new("https://shop.example.com/item");

    [Test]
    public async Task Fetch_HtmlPage_ReturnsContentAndSendsHeaders()
    {
        var handler = new FakeHandler(_ => Html("<html>ok</html>"));

        var page = await Fetch(handler);

        page.Error.Should().BeNull();
        page.Html.Should().Be("<html>ok</html>");
        page.Source.Should().Be(Start);
        handler.Requests.Single().Headers.UserAgent.ToString().Should().Be("MetadataPreview/1.0");
    }

    [Test]
    public async Task Fetch_RelativeRedirect_FollowsToSameHost()
    {
        var handler = new FakeHandler(request => request.RequestUri!.AbsolutePath == "/item"
            ? Redirect(HttpStatusCode.Moved, "/final")
            : Html("final"));

        var page = await Fetch(handler);

        page.Html.Should().Be("final");
        page.Source.Should().Be(new Uri("https://shop.example.com/final"));
    }

    [Test]
    public async Task Fetch_TooManyRedirects_Fails()
    {
        var page = await Fetch(new FakeHandler(_ => Redirect(HttpStatusCode.Redirect, "https://shop.example.com/loop")));

        page.Error.Should().Be("La URL contiene demasiadas redirecciones");
    }

    [Test]
    public async Task Fetch_RedirectWithoutLocation_Fails()
    {
        var page = await Fetch(new FakeHandler(_ => new HttpResponseMessage(HttpStatusCode.TemporaryRedirect)));

        page.Error.Should().Be("La URL contiene demasiadas redirecciones");
    }

    [Test]
    public async Task Fetch_RedirectToPrivateAddress_Fails()
    {
        var page = await Fetch(new FakeHandler(_ => Redirect(HttpStatusCode.PermanentRedirect, "https://192.168.0.10/admin")));

        page.Error.Should().Be("La redirección conduce a una dirección no permitida");
    }

    [Test]
    public async Task Fetch_NotFound_Fails()
    {
        var page = await Fetch(new FakeHandler(_ => new HttpResponseMessage(HttpStatusCode.NotFound)));

        page.Error.Should().Be("No se pudo leer la página indicada");
    }

    [Test]
    public async Task Fetch_NonHtml_Fails()
    {
        var page = await Fetch(new FakeHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("{}", Encoding.UTF8, "application/json"),
        }));

        page.Error.Should().Be("La URL debe apuntar a una página HTML");
    }

    [Test]
    public async Task Fetch_DeclaredLengthTooLarge_Fails()
    {
        var response = Html("small");
        response.Content.Headers.ContentLength = ProductPageReader.MaxResponseBytes + 1;

        var page = await Fetch(new FakeHandler(_ => response));

        page.Error.Should().Be("La página supera el tamaño permitido");
    }

    [Test]
    public async Task Fetch_StreamedBodyTooLarge_FailsSafely()
    {
        var response = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StreamContent(new UnknownLengthStream(new byte[ProductPageReader.MaxResponseBytes + 10])),
        };
        response.Content.Headers.ContentType = new("text/html");

        var page = await Fetch(new FakeHandler(_ => response));

        page.Error.Should().Be("No fue posible obtener una vista previa segura");
    }

    [Test]
    public async Task Fetch_NetworkError_FailsSafely()
    {
        var page = await Fetch(new FakeHandler(_ => throw new SocketException()));

        page.Error.Should().Be("No fue posible obtener una vista previa segura");
    }

    [Test]
    public async Task Fetch_Timeout_ReportsSlowPage()
    {
        var page = await Fetch(new FakeHandler(_ => throw new TaskCanceledException()));

        page.Error.Should().Be("La página tardó demasiado en responder");
    }

    [Test]
    public async Task Fetch_CallerCancelled_Propagates()
    {
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();
        var fetcher = new ProductPageFetcher(new HttpClient(new FakeHandler(_ => throw new TaskCanceledException())));

        var action = () => fetcher.Fetch(Start, cancelled.Token);

        await action.Should().ThrowAsync<OperationCanceledException>();
    }

    private static Task<PaginaProducto> Fetch(HttpMessageHandler handler) =>
        new ProductPageFetcher(new HttpClient(handler)).Fetch(Start, CancellationToken.None);

    private static HttpResponseMessage Html(string body) =>
        new(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, "text/html") };

    private static HttpResponseMessage Redirect(HttpStatusCode status, string location)
    {
        var response = new HttpResponseMessage(status);
        response.Headers.Location = new Uri(location, UriKind.RelativeOrAbsolute);
        return response;
    }

    private sealed class UnknownLengthStream(byte[] buffer) : MemoryStream(buffer)
    {
        public override bool CanSeek => false;
    }

    private sealed class FakeHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        public List<HttpRequestMessage> Requests { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add(request);
            return Task.FromResult(respond(request));
        }
    }
}
