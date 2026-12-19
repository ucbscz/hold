using UCB_Hold.Server.Modules.Inventario.Application;

namespace UCB_Hold.Server.Modules.Inventario.Infrastructure;

public static class ProductPageReader
{
    public const int MaxResponseBytes = 1024 * 1024;
    private const int BufferSize = 16 * 1024;
    private static readonly string[] HtmlMediaTypes = ["text/html", "application/xhtml+xml"];

    public static async Task<PaginaProducto> Read(
        HttpResponseMessage response,
        Uri source,
        CancellationToken cancellationToken
    )
    {
        if (!response.IsSuccessStatusCode)
            return PaginaProducto.Fallida("No se pudo leer la página indicada");
        if (!HtmlMediaTypes.Contains(response.Content.Headers.ContentType?.MediaType))
            return PaginaProducto.Fallida("La URL debe apuntar a una página HTML");
        if (response.Content.Headers.ContentLength > MaxResponseBytes)
            return PaginaProducto.Fallida("La página supera el tamaño permitido");

        return PaginaProducto.Leida(await ReadLimited(response.Content, cancellationToken), source);
    }

    private static async Task<string> ReadLimited(HttpContent content, CancellationToken cancellationToken)
    {
        await using var stream = await content.ReadAsStreamAsync(cancellationToken);
        using var memory = new MemoryStream();
        var buffer = new byte[BufferSize];
        int read;

        while ((read = await stream.ReadAsync(buffer, cancellationToken)) > 0)
        {
            if (memory.Length + read > MaxResponseBytes)
                throw new HttpRequestException("Respuesta demasiado grande");
            await memory.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
        }

        memory.Position = 0;
        using var reader = new StreamReader(memory);
        return await reader.ReadToEndAsync(cancellationToken);
    }
}
