using System.Net;
using System.Net.Sockets;
using FluentAssertions;
using UCB_Hold.Server.Modules.Inventario.Infrastructure;

namespace UCB_Hold.Tests.Unit.Modules.Inventario;

[TestFixture]
public class PublicAddressConnectorTests
{
    [TestCase("127.0.0.1")]
    [TestCase("10.0.0.8")]
    [TestCase("::1")]
    public async Task ResolvePublic_PrivateDestination_Throws(string host)
    {
        var action = () => PublicAddressConnector.ResolvePublic(host, CancellationToken.None);

        await action.Should().ThrowAsync<HttpRequestException>().WithMessage("Destino de red no permitido");
    }

    [Test]
    public async Task ResolvePublic_PublicAddress_ReturnsIt()
    {
        var addresses = await PublicAddressConnector.ResolvePublic("8.8.8.8", CancellationToken.None);

        addresses.Should().Equal(IPAddress.Parse("8.8.8.8"));
    }

    [Test]
    public async Task ConnectAny_ListeningAddress_ReturnsStream()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        try
        {
            var port = ((IPEndPoint)listener.LocalEndpoint).Port;

            await using var stream = await PublicAddressConnector.ConnectAny([IPAddress.Loopback], port, CancellationToken.None);

            stream.Should().BeOfType<NetworkStream>();
        }
        finally
        {
            listener.Stop();
        }
    }

    [Test]
    public async Task ConnectAny_NoAddressConnects_Throws()
    {
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();

        var action = () => PublicAddressConnector.ConnectAny([IPAddress.Loopback], 9, cancelled.Token);

        await action.Should().ThrowAsync<HttpRequestException>().WithMessage("No se pudo conectar al destino");
    }

    [Test]
    public void CreateHandler_DisablesRedirectsAndGuardsConnections()
    {
        using var handler = PublicAddressConnector.CreateHandler();

        handler.AllowAutoRedirect.Should().BeFalse();
        handler.ConnectCallback.Should().NotBeNull();
    }
}
