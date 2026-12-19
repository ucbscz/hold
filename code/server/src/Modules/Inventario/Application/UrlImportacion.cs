using System.Net;

namespace UCB_Hold.Server.Modules.Inventario.Application;

public static class UrlImportacion
{
    private const int HttpsPort = 443;
    private const int MaxLength = 2048;
    private const string Localhost = "localhost";

    public static bool TryValidate(string? value, out Uri uri)
    {
        var valid = Uri.TryCreate(value, UriKind.Absolute, out var parsed) && IsAllowed(parsed);
        uri = valid ? parsed! : null!;
        return valid;
    }

    private static bool IsAllowed(Uri uri) =>
        uri.Scheme == Uri.UriSchemeHttps
        && string.IsNullOrEmpty(uri.UserInfo)
        && uri.Port == HttpsPort
        && uri.AbsoluteUri.Length <= MaxLength
        && IsPublicHost(uri.Host);

    private static bool IsPublicHost(string host) =>
        !string.Equals(host, Localhost, StringComparison.OrdinalIgnoreCase)
        && (!IPAddress.TryParse(host, out var address) || DireccionPublica.Es(address));
}
