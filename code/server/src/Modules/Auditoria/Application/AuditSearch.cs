using System.Globalization;

namespace UCB_Hold.Server.Modules.Auditoria.Application;

public sealed record AuditSearch(string Text, AuditSearchDay? Day)
{
    private static readonly string[] DateFormats =
        ["d/M/yyyy", "dd/MM/yyyy", "d-M-yyyy", "dd-MM-yyyy", "yyyy-MM-dd"];

    public static AuditSearch? Parse(string? buscar) =>
        string.IsNullOrWhiteSpace(buscar)
            ? null
            : new AuditSearch(buscar.Trim().ToLowerInvariant(), ParseDay(buscar.Trim()));

    public static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim().ToLowerInvariant();

    private static AuditSearchDay? ParseDay(string value) =>
        DateTime.TryParseExact(
            value,
            DateFormats,
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeLocal,
            out var date
        )
            ? new AuditSearchDay(date.Date.ToUniversalTime(), date.Date.AddDays(1).ToUniversalTime())
            : null;
}

public sealed record AuditSearchDay(DateTime Start, DateTime End);
