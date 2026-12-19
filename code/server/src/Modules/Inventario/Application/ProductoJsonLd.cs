using System.Text.Json;
using AngleSharp.Dom;

namespace UCB_Hold.Server.Modules.Inventario.Application;

public static class ProductoJsonLd
{
    private const string ProductType = "Product";
    private static readonly JsonDocumentOptions Options = new() { MaxDepth = 32 };

    public static ProductoEstructurado? Read(IDocument document) =>
        document
            .QuerySelectorAll("script[type='application/ld+json']")
            .Select(script => script.TextContent)
            .Where(json => !string.IsNullOrWhiteSpace(json))
            .Select(TryRead)
            .FirstOrDefault(product => product != null);

    private static ProductoEstructurado? TryRead(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json, Options);
            return FindProduct(document.RootElement) is { } product ? FromJson(product) : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static ProductoEstructurado FromJson(JsonElement product) =>
        new(
            ReadString(product, "name"),
            ReadString(product, "model") ?? ReadString(product, "mpn"),
            product.TryGetProperty("brand", out var brand) ? TextOrProperty(brand, "name") : null,
            ReadString(product, "description"),
            product.TryGetProperty("image", out var image) ? ImageUrl(image) : null
        );

    private static JsonElement? FindProduct(JsonElement element) =>
        element.ValueKind switch
        {
            JsonValueKind.Object => FindInObject(element),
            JsonValueKind.Array => FindInArray(element),
            _ => null,
        };

    private static JsonElement? FindInObject(JsonElement element)
    {
        if (IsProduct(element))
            return element;

        return element.TryGetProperty("@graph", out var graph) ? FindProduct(graph) : null;
    }

    private static JsonElement? FindInArray(JsonElement element)
    {
        foreach (var child in element.EnumerateArray())
            if (FindProduct(child) is { } product)
                return product;

        return null;
    }

    private static bool IsProduct(JsonElement element) =>
        element.TryGetProperty("@type", out var type) && TypeNames(type).Any(IsProductName);

    private static IEnumerable<JsonElement> TypeNames(JsonElement type) =>
        type.ValueKind == JsonValueKind.Array ? type.EnumerateArray() : [type];

    private static bool IsProductName(JsonElement name) =>
        name.ValueKind == JsonValueKind.String
        && string.Equals(name.GetString(), ProductType, StringComparison.OrdinalIgnoreCase);

    private static string? ImageUrl(JsonElement image) =>
        image.ValueKind == JsonValueKind.Array ? FirstText(image) : TextOrProperty(image, "url");

    private static string? FirstText(JsonElement array) =>
        array.EnumerateArray().FirstOrDefault() is { ValueKind: JsonValueKind.String } first
            ? first.GetString()
            : null;

    private static string? TextOrProperty(JsonElement value, string property) =>
        value.ValueKind switch
        {
            JsonValueKind.String => value.GetString(),
            JsonValueKind.Object => ReadString(value, property),
            _ => null,
        };

    private static string? ReadString(JsonElement element, string property) =>
        element.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;
}
