using System.Net;
using System.Net.Sockets;
using UCB_Hold.Server.Modules.Inventario.Application;

namespace UCB_Hold.Server.Modules.Inventario.Infrastructure;

public static class PublicAddressConnector
{
    public static SocketsHttpHandler CreateHandler() =>
        new()
        {
            AllowAutoRedirect = false,
            AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate,
            ConnectCallback = Connect,
        };

    public static async Task<IPAddress[]> ResolvePublic(string host, CancellationToken cancellationToken)
    {
        var addresses = await Dns.GetHostAddressesAsync(host, cancellationToken);

        if (addresses.Length == 0 || !addresses.All(DireccionPublica.Es))
            throw new HttpRequestException("Destino de red no permitido");

        return addresses;
    }

    public static async Task<Stream> ConnectAny(
        IEnumerable<IPAddress> addresses,
        int port,
        CancellationToken cancellationToken
    )
    {
        Exception? lastError = null;

        foreach (var address in addresses)
        {
            var socket = new Socket(address.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
            try
            {
                await socket.ConnectAsync(address, port, cancellationToken);
                return new NetworkStream(socket, ownsSocket: true);
            }
            catch (Exception exception) when (exception is SocketException or OperationCanceledException)
            {
                socket.Dispose();
                lastError = exception;
            }
        }

        throw new HttpRequestException("No se pudo conectar al destino", lastError);
    }

    private static async ValueTask<Stream> Connect(
        SocketsHttpConnectionContext context,
        CancellationToken cancellationToken
    ) =>
        await ConnectAny(
            await ResolvePublic(context.DnsEndPoint.Host, cancellationToken),
            context.DnsEndPoint.Port,
            cancellationToken
        );
}
