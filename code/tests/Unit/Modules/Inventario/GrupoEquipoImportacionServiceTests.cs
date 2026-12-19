using Ardalis.Result;
using FluentAssertions;
using Moq;
using UCB_Hold.Server.Modules.Inventario.Application;

namespace UCB_Hold.Tests.Unit.Modules.Inventario;

[TestFixture]
public class GrupoEquipoImportacionServiceTests
{
    private static readonly Uri Source = new("https://shop.example.com/item");
    private Mock<IProductPageFetcher> _fetcher = null!;
    private GrupoEquipoImportacionService _service = null!;

    [SetUp]
    public void SetUp()
    {
        _fetcher = new Mock<IProductPageFetcher>();
        _service = new GrupoEquipoImportacionService(_fetcher.Object);
    }

    [Test]
    public async Task Preview_InvalidUrl_ReturnsErrorWithoutFetching()
    {
        var result = await _service.Preview("http://shop.example.com/item", CancellationToken.None);

        result.Errors.Should().Contain("Ingresa una URL HTTPS pública y válida");
        _fetcher.VerifyNoOtherCalls();
    }

    [Test]
    public async Task Preview_FetchError_ReturnsIt()
    {
        Returns(PaginaProducto.Fallida("La URL debe apuntar a una página HTML"));

        var result = await _service.Preview(Source.AbsoluteUri, CancellationToken.None);

        result.Errors.Should().Contain("La URL debe apuntar a una página HTML");
    }

    [Test]
    public async Task Preview_PageWithoutName_ReturnsNoProductError()
    {
        Returns(PaginaProducto.Leida("<html><head></head></html>", Source));

        var result = await _service.Preview(Source.AbsoluteUri, CancellationToken.None);

        result.Errors.Should().Contain("No se encontraron datos de producto reconocibles");
    }

    [Test]
    public async Task Preview_ProductPage_ReturnsPreview()
    {
        Returns(PaginaProducto.Leida("<html><head><title>Osciloscopio</title></head></html>", Source));

        var result = await _service.Preview(Source.AbsoluteUri, CancellationToken.None);

        result.Status.Should().Be(ResultStatus.Ok);
        result.Value.Nombre.Should().Be("Osciloscopio");
    }

    private void Returns(PaginaProducto page) =>
        _fetcher.Setup(fetcher => fetcher.Fetch(Source, It.IsAny<CancellationToken>())).ReturnsAsync(page);
}
