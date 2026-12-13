using System.Diagnostics;

namespace UCB_Hold.Server.Shared.Observability;

public static class ErrorTrace
{
    public const string ExtensionName = "traceId";

    public static string Of(HttpContext httpContext) =>
        Activity.Current?.TraceId.ToHexString() ?? httpContext.TraceIdentifier;
}
