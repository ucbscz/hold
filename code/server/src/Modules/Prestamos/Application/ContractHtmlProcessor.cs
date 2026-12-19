using System.Globalization;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using UCB_Hold.Server.Modules.Configuracion.Application;

namespace UCB_Hold.Server.Modules.Prestamos.Application;

public sealed class ContractHtmlProcessor
{
    public const int MaxHtmlLength = 2_000_000;
    private const string NoRegistrado = "No registrado";

    private readonly ContractHtmlSanitizer _sanitizer = new();
    private readonly HtmlParser _parser = new();

    public string RenderEquipment(
        string html,
        IReadOnlyCollection<ContractEquipmentData> equipment
    )
    {
        var document = Parse(html);

        foreach (var group in equipment.GroupBy(item => item.IdGrupoEquipo))
        {
            SetCellValue(
                document,
                "imt-code",
                group.Key,
                group.Select(item => item.CodigoImt.ToString(CultureInfo.InvariantCulture))
            );
            SetCellValue(document, "ucb-code", group.Key, group.Select(item => FormatOptionalCode(item.CodigoUcb)));
            SetCellValue(
                document,
                "serial-code",
                group.Key,
                group.Select(item => FormatOptionalCode(item.NumeroSerial))
            );
        }

        return document.Body?.InnerHtml ?? string.Empty;
    }

    public string RenderInstitutionalSigner(string html, ConfiguracionDto config) =>
        RenderInstitutionalSigner(
            html,
            config.NombreJefeCarrera,
            config.CarnetJefeCarrera ?? NoRegistrado,
            config.FirmaJefeCarreraBase64
        );

    public string RenderInstitutionalSigner(
        string html,
        string name,
        string carnet,
        string signature
    )
    {
        var document = Parse(html);
        SetText(document, "institutional-name", name);
        SetText(document, "institutional-carnet", carnet);

        var legacyName = document.QuerySelector(".signature > div:first-child > p");
        if (legacyName != null)
            legacyName.TextContent = name;

        if (ContractHtmlSanitizer.IsSafeImage(signature))
            SetSignature(document, signature);

        return document.Body?.InnerHtml ?? string.Empty;
    }

    private IDocument Parse(string html) => _parser.ParseDocument($"<body>{_sanitizer.Sanitize(html)}</body>");

    private static void SetSignature(IDocument document, string signature)
    {
        foreach (var image in document.QuerySelectorAll("img[data-contract-image='institutional-signature']"))
            image.SetAttribute("src", signature);

        document.QuerySelector(".signature > div:first-child > img")?.SetAttribute("src", signature);
    }

    private static void SetCellValue(
        IDocument document,
        string className,
        int groupId,
        IEnumerable<string> values
    )
    {
        var value = string.Join(", ", values);

        foreach (var cell in document.QuerySelectorAll($".{className}[data-grupo-id='{groupId}']"))
            cell.TextContent = value;
    }

    private static string FormatOptionalCode(string? value) =>
        string.IsNullOrWhiteSpace(value) ? NoRegistrado : value.Trim();

    private static void SetText(IDocument document, string field, string value)
    {
        foreach (var element in document.QuerySelectorAll($"[data-contract-field='{field}']"))
            element.TextContent = value;
    }
}
