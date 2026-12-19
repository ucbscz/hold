using System.Security.Claims;
using FluentAssertions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using UCB_Hold.Server.Modules.Usuarios.Api;
using UCB_Hold.Server.Modules.Usuarios.Application;
using UCB_Hold.Server.Modules.Usuarios.Domain;
using UCB_Hold.Server.Shared.Kernel;
using UCB_Hold.Server.Shared.Persistence;
using UCB_Hold.Tests.Helpers;

namespace UCB_Hold.Tests.Integration.Modules.Usuarios;

[TestFixture]
internal class AuthControllerTests : ServiceTest<IServiceProvider>
{
    private const string Frontend = UsuariosTestHost.FrontendUrl;
    private Mock<IAuthenticationService> _authentication = null!;

    protected override IServiceProvider CreateService(ApplicationDbContext db) => UsuariosTestHost.Build(db);

    [SetUp]
    public async Task SeedUser()
    {
        _authentication = new Mock<IAuthenticationService>();
        Db.Carreras.Add(new Carrera { Id = 1, Nombre = "Ingeniería" });
        Db.Usuarios.Add(new Usuario { Carnet = "U001", Email = "u001@ucb.edu.bo", IdCarrera = 1 });
        await Db.SaveChangesAsync();
    }

    [TestCase(null, "login")]
    [TestCase("registro", "registro")]
    [TestCase("otro", "login")]
    public void External_WithoutProviderCredentials_RedirectsWithConfigurationError(string? origen, string ruta)
    {
        var result = Controller<AuthExternoController>().External(origen);

        result.Should().BeOfType<RedirectResult>().Which.Url
            .Should().Be($"{Frontend}/{ruta}?errorExterno=configuracion");
    }

    [Test]
    public async Task ExternalResult_CancelledSignIn_RedirectsWithCancelledError()
    {
        _authentication.Setup(service => service.AuthenticateAsync(It.IsAny<HttpContext>(), AuthSchemes.External))
            .ReturnsAsync(AuthenticateResult.NoResult());

        var result = await Controller<AuthExternoController>().ExternalResult("registro", default);

        result.Should().BeOfType<RedirectResult>().Which.Url.Should().Be($"{Frontend}/registro?errorExterno=cancelado");
        _authentication.Verify(Signout(), Times.Never);
    }

    [Test]
    public async Task ExternalResult_RejectedAccount_RedirectsWithAccountErrorAndSignsOut()
    {
        SignedIn("ana@gmail.com");

        var result = await Controller<AuthExternoController>().ExternalResult(null, default);

        result.Should().BeOfType<RedirectResult>().Which.Url.Should().Be($"{Frontend}/login?errorExterno=cuenta");
        _authentication.Verify(Signout(), Times.Once);
    }

    [Test]
    public async Task ExternalResult_AcceptedAccount_RedirectsWithExchangeCode()
    {
        SignedIn("u001@ucb.edu.bo");

        var result = await Controller<AuthExternoController>().ExternalResult(null, default);

        result.Should().BeOfType<RedirectResult>().Which.Url.Should().StartWith($"{Frontend}/login?codigo=");
        _authentication.Verify(Signout(), Times.Once);
    }

    [Test]
    public async Task ExchangeExternal_UnknownCode_IsUnauthorizedAndNotCached()
    {
        var controller = Controller<AuthExternoController>();

        var result = await controller.ExchangeExternal(new TokenDto { Token = "nope" }, default);

        result.Should().BeOfType<UnauthorizedObjectResult>().Which.Value.As<Response<object>>().Errors
            .Should().ContainSingle("El acceso con la cuenta institucional expiró o ya fue utilizado");
        controller.Response.Headers.CacheControl.ToString().Should().Be("no-store");
    }

    [Test]
    public async Task ExchangeExternal_RegistrationCode_ReturnsPrefilledDataWithoutCookies()
    {
        var code = await Sut.GetRequiredService<CodigoExternoService>()
            .Create(TipoCodigoExterno.Registro, new IdentidadExterna("google-1", "ana@ucb.edu.bo", "Ana", "Pérez", ""), default);
        var controller = Controller<AuthExternoController>();

        var result = await controller.ExchangeExternal(new TokenDto { Token = code }, default);

        var value = result.Should().BeOfType<OkObjectResult>().Which.Value.As<Response<ExternalAuthResponseDto>>().Value!;
        value.RequiereRegistro.Should().BeTrue();
        value.Email.Should().Be("ana@ucb.edu.bo");
        value.Sesion.Should().BeNull();
        controller.Response.Headers.SetCookie.Should().BeEmpty();
    }

    [Test]
    public async Task ExchangeExternal_LoginCode_OpensSessionInCookies()
    {
        SignedIn("u001@ucb.edu.bo");
        var redirect = (RedirectResult)await Controller<AuthExternoController>().ExternalResult(null, default);
        var code = Uri.UnescapeDataString(redirect.Url.Split("codigo=")[1]);
        var controller = Controller<AuthExternoController>();

        var result = await controller.ExchangeExternal(new TokenDto { Token = code }, default);

        var value = result.Should().BeOfType<OkObjectResult>().Which.Value.As<Response<ExternalAuthResponseDto>>().Value!;
        value.Sesion!.Usuario.Carnet.Should().Be("U001");
        controller.Response.Headers.SetCookie.ToString().Should().Contain(AuthCookieService.RefreshTokenName);
    }

    [Test]
    public async Task Refresh_WithoutCookie_IsUnauthorizedAndClearsCookies()
    {
        var controller = Controller<AuthController>();

        var result = await controller.Refresh(default);

        result.Should().BeOfType<UnauthorizedObjectResult>();
        controller.Response.Headers.SetCookie.ToString().Should().Contain($"{AuthCookieService.AccessTokenName}=;");
    }

    [Test]
    public async Task Logout_ClearsCookies()
    {
        var controller = Controller<AuthController>();
        controller.Request.Headers.Cookie = $"{AuthCookieService.RefreshTokenName}=token";

        var result = await controller.Logout(default);

        result.Should().BeOfType<NoContentResult>();
        controller.Response.Headers.SetCookie.ToString().Should().Contain($"{AuthCookieService.RefreshTokenName}=;");
    }

    private T Controller<T>()
        where T : ControllerBase
    {
        var controller = ActivatorUtilities.CreateInstance<T>(Sut);
        var requestServices = new ServiceCollection().AddSingleton(_authentication.Object).BuildServiceProvider();
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { RequestServices = requestServices },
        };
        return controller;
    }

    private void SignedIn(string email)
    {
        var identity = new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, "google-1"), new Claim(ClaimTypes.Email, email)],
            AuthSchemes.External
        );
        _authentication.Setup(service => service.AuthenticateAsync(It.IsAny<HttpContext>(), AuthSchemes.External))
            .ReturnsAsync(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), AuthSchemes.External)));
    }

    private static System.Linq.Expressions.Expression<Func<IAuthenticationService, Task>> Signout() =>
        service => service.SignOutAsync(It.IsAny<HttpContext>(), AuthSchemes.External, It.IsAny<AuthenticationProperties?>());
}
