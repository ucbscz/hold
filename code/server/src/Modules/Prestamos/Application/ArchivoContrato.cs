namespace UCB_Hold.Server.Modules.Prestamos.Application;

public sealed record ArchivoContrato(string? Nombre, string? TipoContenido, long Tamano, Stream Contenido)
{
    private const string HtmlContentType = "text/html";
    private const string HtmlExtension = ".html";

    public string? Rechazo()
    {
        if (Tamano == 0)
            return "Archivo HTML requerido";

        if (Tamano > ContractHtmlProcessor.MaxHtmlLength)
            return "El contrato supera el tamaño máximo permitido";

        return EsHtml() ? null : "El contrato debe ser un archivo HTML";
    }

    private bool EsHtml() =>
        string.Equals(TipoContenido, HtmlContentType, StringComparison.OrdinalIgnoreCase)
        && string.Equals(Path.GetExtension(Nombre), HtmlExtension, StringComparison.OrdinalIgnoreCase);
}
