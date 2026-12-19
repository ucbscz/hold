using Ardalis.Result;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Net.Http.Headers;
using UCB_Hold.Server.Modules.Usuarios.Application;
using UCB_Hold.Server.Shared.Web;

namespace UCB_Hold.Server.Modules.Usuarios.Api;

[AllowAnonymous]
[EnableRateLimiting(RequestLimits.AuthPolicy)]
[Route("api/auth/externo")]
public class AuthExternoController(
    AutenticacionExternaService external,
    ExternalAuthRedirects redirects,
    ExternalIdentityScheme externalScheme,
    AuthCookieService cookies
) : ApiController
{
    [HttpGet]
    public IActionResult External([FromQuery] string? origen)
    {
        if (!externalScheme.IsConfigured)
            return Redirect(redirects.Error(origen, ExternalAuthRedirects.ConfiguracionFaltante));

        return Challenge(
            new AuthenticationProperties { RedirectUri = ExternalAuthRedirects.Resultado(origen) },
            externalScheme.Name
        );
    }

    [HttpGet("resultado")]
    public async Task<IActionResult> ExternalResult(
        [FromQuery] string? origen,
        CancellationToken cancellationToken
    )
    {
        var authentication = await HttpContext.AuthenticateAsync(AuthSchemes.External);
        if (!authentication.Succeeded)
            return Redirect(redirects.Error(origen, ExternalAuthRedirects.AccesoCancelado));

        var destino = await external.Completar(authentication.Principal!, origen, cancellationToken);
        await HttpContext.SignOutAsync(AuthSchemes.External);
        return Redirect(destino);
    }

    [HttpPost("intercambiar")]
    public async Task<IActionResult> ExchangeExternal(
        [FromBody] TokenDto request,
        CancellationToken cancellationToken
    )
    {
        Response.Headers.CacheControl = CacheControlHeaderValue.NoStoreString;
        var result = await external.Exchange(request.Token, cancellationToken);
        if (!result.IsSuccess)
            return ToResponse(result);

        WriteSession(result.Value.Sesion);
        return ToResponse(Result<ExternalAuthResponseDto>.Success(ExternalAuthResponseDto.From(result.Value)));
    }

    private void WriteSession(LoginDto? session)
    {
        if (session != null)
            cookies.Write(Response.Cookies, session);
    }
}
