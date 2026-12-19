using Microsoft.Extensions.Options;

namespace UCB_Hold.Server.Modules.Usuarios.Application;

public sealed class ExternalAuthRedirects(IOptions<AuthenticationSettings> settings)
{
    public const string ConfiguracionFaltante = "configuracion";
    public const string AccesoCancelado = "cancelado";
    public const string CuentaRechazada = "cuenta";

    private readonly string _frontendUrl = settings.Value.FrontendBaseUrl;

    public string Error(string? origen, string motivo) =>
        $"{_frontendUrl}/{Ruta(origen)}?errorExterno={motivo}";

    public string Login(string codigo) =>
        $"{_frontendUrl}/login?codigo={Uri.EscapeDataString(codigo)}";

    public static string Resultado(string? origen) =>
        $"/api/auth/externo/resultado?origen={Ruta(origen)}";

    private static string Ruta(string? origen) =>
        origen == TipoCodigoExterno.Registro ? TipoCodigoExterno.Registro : TipoCodigoExterno.Login;
}
