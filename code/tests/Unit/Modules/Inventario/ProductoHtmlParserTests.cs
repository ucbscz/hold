using FluentAssertions;
using UCB_Hold.Server.Modules.Inventario.Application;

namespace UCB_Hold.Tests.Unit.Modules.Inventario;

[TestFixture]
public class ProductoHtmlParserTests
{
    private static readonly Uri Source = new("https://shop.example.com/items/scope");

    [Test]
    public void Parse_JsonLdProduct_ReadsStructuredData()
    {
        var html = Page(Script("""
            {"@type":"Product","name":"  Osciloscopio   digital ","model":"DS1054","description":"Cuatro canales",
             "brand":{"@type":"Brand","name":"Rigol"},"image":"/img/scope.png"}
            """));

        var preview = ProductoHtmlParser.Parse(html, Source);

        preview.Nombre.Should().Be("Osciloscopio digital");
        preview.Modelo.Should().Be("DS1054");
        preview.Marca.Should().Be("Rigol");
        preview.Descripcion.Should().Be("Cuatro canales");
        preview.UrlImagen.Should().Be("https://shop.example.com/img/scope.png");
        preview.UrlDataSheet.Should().BeNull();
        preview.UrlOrigen.Should().Be(Source.AbsoluteUri);
    }

    [Test]
    public void Parse_ProductInsideGraphWithTypeArray_UsesMpnBrandTextAndFirstImage()
    {
        var html = Page(Script("""
            {"@graph":[{"@type":"WebPage"},{"@type":["Thing","product"],"name":"Fuente","mpn":"PS-30",
             "brand":"Tektronix","image":["https://cdn.example.com/a.png","https://cdn.example.com/b.png"]}]}
            """));

        var preview = ProductoHtmlParser.Parse(html, Source);

        preview.Nombre.Should().Be("Fuente");
        preview.Modelo.Should().Be("PS-30");
        preview.Marca.Should().Be("Tektronix");
        preview.UrlImagen.Should().Be("https://cdn.example.com/a.png");
    }

    [Test]
    public void Parse_ImageObjectAndRootArray_ReadsImageUrl()
    {
        var html = Page(Script("""
            [{"@type":"Organization"},{"@type":"Product","name":"Multimetro","image":{"url":"https://cdn.example.com/m.png"}}]
            """));

        ProductoHtmlParser.Parse(html, Source).UrlImagen.Should().Be("https://cdn.example.com/m.png");
    }

    [Test]
    public void Parse_UnsupportedJsonValues_FallsBackToMetaTags()
    {
        var html = Page(
            Script("{ invalid json"),
            Script("   "),
            Script("""{"@type":"Organization","name":"Tienda"}"""),
            Script("""{"@type":5,"name":"Sin tipo"}"""),
            Script("""{"@type":"Product","brand":7,"image":[5],"name":12}"""),
            """
            <meta property="og:title" content="Generador de funciones">
            <meta property="product:brand" content="Siglent">
            <meta name="description" content="Descripcion meta">
            <meta property="og:image" content="http://insecure.example.com/x.png">
            """
        );

        var preview = ProductoHtmlParser.Parse(html, Source);

        preview.Nombre.Should().Be("Generador de funciones");
        preview.Marca.Should().Be("Siglent");
        preview.Descripcion.Should().Be("Descripcion meta");
        preview.UrlImagen.Should().BeNull();
        preview.Modelo.Should().BeEmpty();
    }

    [Test]
    public void Parse_WithoutProductData_UsesTitleAndOgDescription()
    {
        var html = "<html><head><title>Pagina</title><meta property=\"og:description\" content=\"Resumen\"></head><body></body></html>";

        var preview = ProductoHtmlParser.Parse(html, Source);

        preview.Nombre.Should().Be("Pagina");
        preview.Descripcion.Should().Be("Resumen");
        preview.UrlImagen.Should().BeNull();
    }

    [Test]
    public void Parse_LongValuesAndPdfSource_AreLimited()
    {
        var pdf = new Uri("https://shop.example.com/docs/manual.PDF");
        var html = Page(Script(
            $$"""{"@type":"Product","name":"{{new string('n', 80)}}","description":"{{new string('d', 300)}}","image":"https://cdn.example.com/{{new string('i', 250)}}.png"}"""
        ));

        var preview = ProductoHtmlParser.Parse(html, pdf);

        preview.Nombre.Should().HaveLength(50);
        preview.Descripcion.Should().HaveLength(200);
        preview.UrlImagen.Should().BeNull();
        preview.UrlDataSheet.Should().Be(pdf.AbsoluteUri);
    }

    private static string Script(string json) => $"<script type=\"application/ld+json\">{json}</script>";

    private static string Page(params string[] head) =>
        $"<html><head><title>Fallback</title>{string.Join(string.Empty, head)}</head><body></body></html>";
}
