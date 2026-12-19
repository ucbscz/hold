namespace UCB_Hold.Server.Modules.Auditoria.Application;

public sealed record AuditLogFilter(
    string? Entidad,
    string? Actor,
    string? Accion,
    DateTime? Desde,
    DateTime? Hasta,
    AuditSearch? Busqueda
)
{
    public const int MaxResults = 300;

    public static AuditLogFilter Create(
        string? entidad,
        string? actor,
        string? accion,
        DateTime? desde,
        DateTime? hasta,
        string? buscar
    ) =>
        new(
            OrNull(entidad),
            AuditSearch.Normalize(actor),
            OrNull(accion),
            desde?.ToUniversalTime(),
            hasta?.ToUniversalTime(),
            AuditSearch.Parse(buscar)
        );

    private static string? OrNull(string? value) => string.IsNullOrWhiteSpace(value) ? null : value;
}
