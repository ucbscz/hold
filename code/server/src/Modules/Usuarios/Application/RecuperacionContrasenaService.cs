using Ardalis.Result;
using UCB_Hold.Server.Modules.Usuarios.Domain;

namespace UCB_Hold.Server.Modules.Usuarios.Application;

public sealed class RecuperacionContrasenaService(
    ICodigoAutenticacionRepository codes,
    IUsuarioCuentaRepository cuentas,
    EmailDeliveryService emailDelivery
)
{
    private const string ResetCodeType = "recuperar_contrasena";
    private const int MaxEmailLength = 255;
    private const int CodeLength = 6;
    private static readonly TimeSpan TokenLifetime = TimeSpan.FromMinutes(30);

    public async Task<Result<object>> Request(string email, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(email) || email.Length > MaxEmailLength)
            return Result<object>.Invalid(new ValidationError("Email", "Ingresa un correo institucional válido"));

        var normalizedEmail = Normalize(email);
        var user = await cuentas.GetTrackedByEmail(normalizedEmail, cancellationToken);
        if (user == null)
            return Result<object>.NotFound("No encontramos una cuenta con ese correo");

        if (!emailDelivery.IsEnabled)
            return Result<object>.Error("El envío de correo no está configurado. Contacta con un administrador");

        var token = AuthTokenGenerator.CreateNumericCode();
        await codes.Create(ResetCode(normalizedEmail, token, user.Email), cancellationToken);
        return await emailDelivery.SendPasswordReset(user.Email, token, TokenLifetime, cancellationToken)
            ? Result<object>.Success(null!)
            : Result<object>.Error("No se pudo enviar el correo de recuperación");
    }

    public async Task<Result<object>> Reset(
        string email,
        string token,
        string password,
        CancellationToken cancellationToken
    )
    {
        var rejection = IsMalformed(email, token) ? InvalidToken() : ResetPasswordRules.Validate(password);
        if (rejection != null)
            return rejection;

        var normalizedEmail = Normalize(email);
        var user = await ConsumeCode(normalizedEmail, token, cancellationToken)
            ? await cuentas.GetTrackedByEmail(normalizedEmail, cancellationToken)
            : null;
        if (user == null)
            return InvalidToken();

        user.RestablecerContrasena(PasswordHashing.Hash(password));
        await cuentas.Save(user, cancellationToken);
        return Result<object>.Success(null!);
    }

    private async Task<bool> ConsumeCode(string normalizedEmail, string token, CancellationToken cancellationToken)
    {
        var hash = CodeHash(normalizedEmail, token);
        var code = await codes.GetActive(hash, cancellationToken);
        return code?.Tipo == ResetCodeType && await codes.Consume(hash, cancellationToken);
    }

    private static bool IsMalformed(string email, string token) =>
        string.IsNullOrWhiteSpace(email)
        || email.Length > MaxEmailLength
        || string.IsNullOrWhiteSpace(token)
        || token.Length != CodeLength;

    private static CodigoAutenticacion ResetCode(string normalizedEmail, string token, string email) =>
        new()
        {
            Hash = CodeHash(normalizedEmail, token),
            Tipo = ResetCodeType,
            Email = email,
            IdentidadExternaId = string.Empty,
            Nombre = string.Empty,
            ApellidoPaterno = string.Empty,
            ApellidoMaterno = string.Empty,
            Expira = DateTime.UtcNow.Add(TokenLifetime),
        };

    private static string CodeHash(string normalizedEmail, string token) =>
        AuthTokenGenerator.Hash($"{normalizedEmail}:{token}");

    private static string Normalize(string email) => email.Trim().ToLowerInvariant();

    private static Result<object> InvalidToken() =>
        Result<object>.Invalid(new ValidationError("Token", "El enlace ya fue utilizado o expiró"));
}
