using System.Reflection;
using System.Text.Json;

namespace UCB_Hold.Server.Modules.Auditoria.Application;

public static class AuditChangeDetail
{
    public static string? Build<T>(T? previous, T? current)
    {
        if (previous == null || current == null)
            return null;

        var changes = AuditFields.Visible<T>()
            .Select(property => CreateChange(property, previous, current))
            .OfType<object>()
            .ToList();

        if (changes.Count == 0)
            return JsonSerializer.Serialize(new { texto = "No se detectaron cambios visibles." });

        return JsonSerializer.Serialize(new
        {
            texto = changes.Count == 1 ? "Se modificó 1 campo." : $"Se modificaron {changes.Count} campos.",
            cambios = changes,
        });
    }

    public static string? BuildCreated<T>(T? current) => BuildSnapshot(current, true);

    public static string? BuildDeleted<T>(T? previous) => BuildSnapshot(previous, false);

    private static string? BuildSnapshot<T>(T? value, bool created)
    {
        if (value == null)
            return null;

        var changes = AuditFields.Visible<T>()
            .Select(property => CreateSnapshot(property, value, created))
            .OfType<object>()
            .ToList();

        return JsonSerializer.Serialize(new
        {
            texto = created ? "Se registraron los datos iniciales." : "Se conservaron los datos visibles previos a la eliminación.",
            cambios = changes,
        });
    }

    private static object? CreateChange<T>(PropertyInfo property, T previous, T current)
    {
        var previousValue = property.GetValue(previous);
        var currentValue = property.GetValue(current);

        return AuditValue.AreEqual(previousValue, currentValue)
            ? null
            : CreateEntry(property, AuditValue.Format(previousValue), AuditValue.Format(currentValue));
    }

    private static object? CreateSnapshot<T>(PropertyInfo property, T value, bool created)
    {
        var propertyValue = property.GetValue(value);

        if (AuditValue.IsBlank(propertyValue))
            return null;

        var formatted = AuditValue.Format(propertyValue);
        return created
            ? CreateEntry(property, null, formatted)
            : CreateEntry(property, formatted, null);
    }

    private static object CreateEntry(PropertyInfo property, string? previous, string? current)
    {
        var isProtected = AuditFields.IsProtected(property);

        return new
        {
            campo = AuditFields.LabelOf(property),
            protegido = isProtected,
            anterior = isProtected ? null : previous,
            nuevo = isProtected ? null : current,
        };
    }
}
