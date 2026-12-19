using System.Security.Claims;

namespace UCB_Hold.Server.Modules.Usuarios.Application;

public sealed record IdentidadExterna(
    string Id,
    string Email,
    string Nombre,
    string ApellidoPaterno,
    string ApellidoMaterno
)
{
    public static IdentidadExterna From(ClaimsPrincipal principal)
    {
        var apellidos = Claim(principal, ClaimTypes.Surname).Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
        return new IdentidadExterna(
            principal.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty,
            Claim(principal, ClaimTypes.Email).ToLowerInvariant(),
            NombrePila(principal),
            apellidos.ElementAtOrDefault(0) ?? string.Empty,
            apellidos.ElementAtOrDefault(1) ?? string.Empty
        );
    }

    private static string NombrePila(ClaimsPrincipal principal)
    {
        var givenName = Claim(principal, ClaimTypes.GivenName);
        return givenName.Length > 0
            ? givenName
            : Claim(principal, ClaimTypes.Name).Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault()
                ?? string.Empty;
    }

    private static string Claim(ClaimsPrincipal principal, string type) =>
        principal.FindFirstValue(type)?.Trim() ?? string.Empty;
}
