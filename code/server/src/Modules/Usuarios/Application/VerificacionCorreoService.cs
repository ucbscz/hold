using Ardalis.Result;
using Microsoft.Extensions.Options;
using UsuarioEntity = UCB_Hold.Server.Modules.Usuarios.Domain.Usuario;

namespace UCB_Hold.Server.Modules.Usuarios.Application;

public sealed class VerificacionCorreoService(
    IUsuarioCuentaRepository cuentas,
    EmailDeliveryService emailDelivery,
    IOptions<AuthenticationSettings> authentication
)
{
    private const int MaxTokenLength = 256;
    private const int MaxEmailLength = 255;
    private static readonly TimeSpan TokenLifetime = TimeSpan.FromHours(24);
    private readonly string _frontendUrl = authentication.Value.FrontendBaseUrl;

    public async Task<bool> Issue(UsuarioEntity user, CancellationToken cancellationToken)
    {
        var token = AuthTokenGenerator.Create();
        user.TokenVerificacionHash = AuthTokenGenerator.Hash(token);
        user.TokenVerificacionExpira = DateTime.UtcNow.Add(TokenLifetime);
        await cuentas.Save(user, cancellationToken);
        var url = $"{_frontendUrl}/verificar?token={Uri.EscapeDataString(token)}";
        return await emailDelivery.SendVerification(user.Email, url, TokenLifetime, cancellationToken);
    }

    public async Task<Result<object>> Confirm(string token, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(token) || token.Length > MaxTokenLength)
            return Result<object>.Invalid(new ValidationError("Token", "Enlace de verificación inválido"));

        return await cuentas.ConfirmEmail(AuthTokenGenerator.Hash(token), cancellationToken)
            ? Result<object>.Success(null!)
            : Result<object>.Invalid(new ValidationError("Token", "El enlace ya fue utilizado o expiró"));
    }

    public async Task<Result<object>> Resend(string email, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(email) || email.Length > MaxEmailLength)
            return Result<object>.Success(null!);

        var user = await cuentas.GetTrackedByEmail(email.Trim().ToLowerInvariant(), cancellationToken);
        if (user is { EmailVerificado: false })
            await Issue(user, cancellationToken);

        return Result<object>.Success(null!);
    }
}
