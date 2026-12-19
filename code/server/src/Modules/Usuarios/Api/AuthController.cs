using Ardalis.Result;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Net.Http.Headers;
using UCB_Hold.Server.Modules.Usuarios.Application;
using UCB_Hold.Server.Shared.Web;

namespace UCB_Hold.Server.Modules.Usuarios.Api;

[AllowAnonymous]
[EnableRateLimiting(RequestLimits.AuthPolicy)]
[Route("api/auth")]
public class AuthController(SesionService sesiones, AuthCookieService cookies) : ApiController
{
    [HttpPost("login")]
    public async Task<IActionResult> Login(
        [FromBody] LoginRequestDto request,
        CancellationToken cancellationToken
    ) => SessionResponse(await sesiones.Login(request.Email, request.Contrasena, cancellationToken));

    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh(CancellationToken cancellationToken)
    {
        var result = await sesiones.Refresh(AuthCookieService.RefreshToken(Request.Cookies), cancellationToken);
        if (!result.IsSuccess)
            cookies.Clear(Response.Cookies);
        return SessionResponse(result);
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        await sesiones.Logout(AuthCookieService.RefreshToken(Request.Cookies), cancellationToken);
        cookies.Clear(Response.Cookies);
        return NoContent();
    }

    private IActionResult SessionResponse(Result<LoginDto> result)
    {
        Response.Headers.CacheControl = CacheControlHeaderValue.NoStoreString;
        if (!result.IsSuccess)
            return ToResponse(result);

        cookies.Write(Response.Cookies, result.Value);
        return ToResponse(Result<AuthSessionResponseDto>.Success(AuthSessionResponseDto.From(result.Value)));
    }
}
