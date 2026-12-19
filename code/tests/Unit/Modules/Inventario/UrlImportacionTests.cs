using FluentAssertions;
using UCB_Hold.Server.Modules.Inventario.Application;

namespace UCB_Hold.Tests.Unit.Modules.Inventario;

[TestFixture]
public class UrlImportacionTests
{
    [TestCase(null)]
    [TestCase("")]
    [TestCase("not a url")]
    [TestCase("/relative/path")]
    [TestCase("http://example.com/product")]
    [TestCase("ftp://example.com/product")]
    [TestCase("https://user:pass@example.com/product")]
    [TestCase("https://example.com:8443/product")]
    [TestCase("https://localhost/product")]
    [TestCase("https://LOCALHOST/product")]
    [TestCase("https://127.0.0.1/product")]
    [TestCase("https://10.1.2.3/product")]
    [TestCase("https://[::1]/product")]
    public void TryValidate_RejectedUrl_ReturnsFalse(string? url)
    {
        UrlImportacion.TryValidate(url, out var uri).Should().BeFalse();
        uri.Should().BeNull();
    }

    [Test]
    public void TryValidate_TooLongUrl_ReturnsFalse() =>
        UrlImportacion.TryValidate("https://example.com/" + new string('a', 2048), out _).Should().BeFalse();

    [TestCase("https://example.com/product")]
    [TestCase("https://example.com:443/product")]
    [TestCase("https://8.8.8.8/product")]
    public void TryValidate_PublicHttpsUrl_ReturnsUri(string url)
    {
        UrlImportacion.TryValidate(url, out var uri).Should().BeTrue();
        uri.Host.Should().NotBeNullOrEmpty();
    }
}
