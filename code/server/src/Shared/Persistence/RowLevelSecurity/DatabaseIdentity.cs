using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;

namespace UCB_Hold.Server.Shared.Persistence.RowLevelSecurity;

public sealed record DatabaseIdentity(string Carnet, string Rol)
{
    public const string SystemRole = "sistema";
    public const string AnonymousRole = "anonimo";
    public const string AuthenticatedRole = "usuario";

    public static DatabaseIdentity From(HttpContext? context)
    {
        if (context == null)
            return new(string.Empty, SystemRole);

        var identity = context.User.Identity as ClaimsIdentity;
        var carnet = AuthenticatedCarnet(identity);

        if (carnet.Length == 0 || AllowsAnonymous(context))
            return new(carnet, AnonymousRole);

        return new(carnet, RoleOf(identity!));
    }

    public DatabaseIdentity AsSystem() => this with { Rol = SystemRole };

    private static string AuthenticatedCarnet(ClaimsIdentity? identity) =>
        identity?.IsAuthenticated == true ? identity.Name ?? string.Empty : string.Empty;

    private static bool AllowsAnonymous(HttpContext context) =>
        context.GetEndpoint()?.Metadata.GetMetadata<IAllowAnonymous>() != null;

    private static string RoleOf(ClaimsIdentity identity)
    {
        var rol = identity.FindFirst(identity.RoleClaimType)?.Value;
        return string.IsNullOrWhiteSpace(rol) ? AuthenticatedRole : rol;
    }
}
