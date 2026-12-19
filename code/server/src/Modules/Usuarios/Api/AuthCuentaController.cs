using Ardalis.Result;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using UCB_Hold.Server.Modules.Usuarios.Application;
using UCB_Hold.Server.Shared.Web;

namespace UCB_Hold.Server.Modules.Usuarios.Api;

[AllowAnonymous]
[EnableRateLimiting(RequestLimits.AuthPolicy)]
[Route("api/auth")]
public class AuthCuentaController(
    VerificacionCorreoService verification,
    RecuperacionContrasenaService passwordRecovery
) : ApiController
{
    [HttpPost("verificar")]
    public async Task<IActionResult> Verify(
        [FromBody] TokenDto request,
        CancellationToken cancellationToken
    ) => ToResponse(await verification.Confirm(request.Token, cancellationToken));

    [HttpPost("reenviar")]
    public async Task<IActionResult> Resend(
        [FromBody] EmailDto request,
        CancellationToken cancellationToken
    ) => ToResponse(await verification.Resend(request.Email, cancellationToken));

    [HttpPost("recuperar")]
    public async Task<IActionResult> RequestPasswordReset(
        [FromBody] EmailDto request,
        CancellationToken cancellationToken
    )
    {
        var result = await passwordRecovery.Request(request.Email, cancellationToken);
        return result.Status == ResultStatus.Error
            ? StatusCode(
                StatusCodes.Status503ServiceUnavailable,
                new { Status = 503, Errors = result.Errors.ToList() }
            )
            : ToResponse(result);
    }

    [HttpPost("restablecer")]
    public async Task<IActionResult> ResetPassword(
        [FromBody] ResetPasswordDto request,
        CancellationToken cancellationToken
    ) => ToResponse(
        await passwordRecovery.Reset(request.Email, request.Token, request.Contrasena, cancellationToken)
    );
}
