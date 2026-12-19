using System.IdentityModel.Tokens.Jwt;
using UCB_Hold.Server.Modules.Auditoria.Application;

namespace UCB_Hold.Server.Modules.Auditoria.Infrastructure;

public sealed class HttpUsuarioActual(IHttpContextAccessor httpContextAccessor) : IUsuarioActual
{
    public string? Carnet =>
        httpContextAccessor.HttpContext?.User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
}
