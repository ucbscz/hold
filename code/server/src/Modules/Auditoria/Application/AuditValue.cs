using System.Collections;
using System.Globalization;

namespace UCB_Hold.Server.Modules.Auditoria.Application;

internal static class AuditValue
{
    private const string NoValue = "Sin valor";
    private const int MaxLength = 180;

    public static bool AreEqual(object? previous, object? current)
    {
        if (ReferenceEquals(previous, current))
            return true;
        if (previous == null || current == null)
            return false;

        return AsSequence(previous) is { } previousItems && AsSequence(current) is { } currentItems
            ? previousItems.SequenceEqual(currentItems)
            : Equals(previous, current);
    }

    public static string Format(object? value)
    {
        var formatted = Describe(value);
        return formatted.Length <= MaxLength ? formatted : $"{formatted[..(MaxLength - 3)]}...";
    }

    public static bool IsBlank(object? value) =>
        value == null || value is string text && string.IsNullOrWhiteSpace(text);

    private static IEnumerable<object?>? AsSequence(object value) =>
        value is IEnumerable items and not string ? items.Cast<object?>() : null;

    private static string Describe(object? value) =>
        value switch
        {
            null => NoValue,
            string text => text,
            IEnumerable values => string.Join(", ", values.Cast<object?>().Select(Format)),
            _ => DescribeScalar(value),
        };

    private static string DescribeScalar(object value) =>
        value switch
        {
            bool boolean => boolean ? "Sí" : "No",
            DateTime dateTime => dateTime.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture),
            DateOnly date => date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture),
            IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
            _ => value.ToString() ?? NoValue,
        };
}
