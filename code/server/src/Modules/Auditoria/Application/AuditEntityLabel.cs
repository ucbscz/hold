using System.Globalization;

namespace UCB_Hold.Server.Modules.Auditoria.Application;

public sealed record AuditEntityLabel(int Id, string Name)
{
    public static HashSet<int> NumericIds(IEnumerable<string> ids) =>
        ids.Select(value => int.TryParse(value, out var id) ? id : (int?)null)
            .OfType<int>()
            .ToHashSet();

    public static Dictionary<string, string> ToNames(IEnumerable<AuditEntityLabel> labels) =>
        labels.ToDictionary(
            item => item.Id.ToString(CultureInfo.InvariantCulture),
            item => item.Name
        );
}
