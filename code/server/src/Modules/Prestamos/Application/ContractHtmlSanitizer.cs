using System.Text.RegularExpressions;
using AngleSharp.Html.Parser;
using Ganss.Xss;

namespace UCB_Hold.Server.Modules.Prestamos.Application;

public sealed partial class ContractHtmlSanitizer
{
    private static readonly string[] AllowedTags =
    [
        "div",
        "h1",
        "img",
        "p",
        "strong",
        "table",
        "thead",
        "tbody",
        "tr",
        "th",
        "td",
        "br",
    ];

    private static readonly string[] AllowedAttributes =
    [
        "class",
        "id",
        "src",
        "alt",
        "colspan",
        "style",
        "data-grupo-id",
        "data-carnet",
        "data-contract-field",
        "data-contract-image",
    ];

    private readonly HtmlSanitizer _sanitizer;
    private readonly HtmlParser _parser = new();

    public ContractHtmlSanitizer()
    {
        _sanitizer = new HtmlSanitizer();
        _sanitizer.AllowedTags.Clear();
        _sanitizer.AllowedTags.UnionWith(AllowedTags);
        _sanitizer.AllowedAttributes.Clear();
        _sanitizer.AllowedAttributes.UnionWith(AllowedAttributes);
        _sanitizer.AllowedCssProperties.Clear();
        _sanitizer.AllowedCssProperties.Add("text-align");
        _sanitizer.AllowedSchemes.Clear();
        _sanitizer.AllowedSchemes.Add("data");
    }

    public static bool IsSafeImage(string? source) => source != null && SafeImageDataUri().IsMatch(source);

    public string Sanitize(string html)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(html);

        if (html.Length > ContractHtmlProcessor.MaxHtmlLength)
            throw new ArgumentException("El contrato supera el tamaño máximo permitido.", nameof(html));

        var document = _parser.ParseDocument($"<body>{_sanitizer.Sanitize(html)}</body>");
        var images = document.Body?.QuerySelectorAll("img");

        if (images == null)
            return string.Empty;

        foreach (var image in images.Where(image => !IsSafeImage(image.GetAttribute("src"))))
            image.RemoveAttribute("src");

        return document.Body?.InnerHtml ?? string.Empty;
    }

    [GeneratedRegex(
        "^data:image/(?:png|jpeg|gif|webp);base64,[A-Za-z0-9+/]+={0,2}$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        matchTimeoutMilliseconds: 500
    )]
    private static partial Regex SafeImageDataUri();
}
