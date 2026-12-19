using System.Security.Claims;
using Ardalis.Result;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using UCB_Hold.Server.Modules.Usuarios.Application;
using UCB_Hold.Server.Modules.Usuarios.Domain;
using UCB_Hold.Server.Shared.Persistence;
using UCB_Hold.Tests.Helpers;

namespace UCB_Hold.Tests.Integration.Modules.Usuarios;

[TestFixture]
internal class AutenticacionExternaServiceTests : ServiceTest<AutenticacionExternaService>
{
    private IServiceProvider _provider = null!;

    protected override AutenticacionExternaService CreateService(ApplicationDbContext db)
    {
        _provider = UsuariosTestHost.Build(db);
        return _provider.GetRequiredService<AutenticacionExternaService>();
    }

    [SetUp]
    public async Task SeedCarrera()
    {
        Db.Carreras.Add(new Carrera { Id = 1, Nombre = "Ingeniería" });
        await Db.SaveChangesAsync();
    }

    [Test]
    public async Task Begin_WithoutExternalId_IsUnauthorized()
    {
        var result = await Sut.Begin(Principal(null, "ana@ucb.edu.bo"), default);

        result.Status.Should().Be(ResultStatus.Unauthorized);
        result.Errors.Should().ContainSingle("Debes usar una cuenta institucional @ucb.edu.bo");
    }

    [Test]
    public async Task Begin_WithForeignEmail_IsUnauthorized()
    {
        var result = await Sut.Begin(Principal("google-1", "ana@gmail.com"), default);

        result.Status.Should().Be(ResultStatus.Unauthorized);
    }

    [Test]
    public async Task Begin_NewUser_IssuesRegistrationCodeWithNamesFromClaims()
    {
        var principal = Principal("google-1", " Ana@UCB.edu.bo ", name: "Ana María", surname: "Pérez Gómez López");

        var code = await Sut.Begin(principal, default);
        var exchange = await Sut.Exchange(code.Value, default);

        exchange.IsSuccess.Should().BeTrue();
        exchange.Value.RequiereRegistro.Should().BeTrue();
        exchange.Value.CodigoRegistro.Should().Be(code.Value);
        exchange.Value.Email.Should().Be("ana@ucb.edu.bo");
        exchange.Value.Nombre.Should().Be("Ana");
        exchange.Value.ApellidoPaterno.Should().Be("Pérez");
        exchange.Value.ApellidoMaterno.Should().Be("Gómez López");
        exchange.Value.Sesion.Should().BeNull();
    }

    [Test]
    public async Task Begin_GivenNameClaim_TakesPrecedenceOverFullName()
    {
        var principal = Principal("google-1", "ana@ucb.edu.bo", name: "Ana María", givenName: " Anita ");

        var exchange = await Sut.Exchange((await Sut.Begin(principal, default)).Value, default);

        exchange.Value.Nombre.Should().Be("Anita");
        exchange.Value.ApellidoPaterno.Should().BeEmpty();
        exchange.Value.ApellidoMaterno.Should().BeEmpty();
    }

    [Test]
    public async Task Begin_EmailLinkedToAnotherIdentity_IsUnauthorized()
    {
        await SeedUser(identidadExternaId: "google-other");

        var result = await Sut.Begin(Principal("google-1", "u001@ucb.edu.bo"), default);

        result.Status.Should().Be(ResultStatus.Unauthorized);
        result.Errors.Should().ContainSingle("El correo ya está vinculado con otra cuenta institucional");
    }

    [Test]
    public async Task Begin_ExistingUser_LinksIdentityAndExchangeOpensSessionOnce()
    {
        await SeedUser(identidadExternaId: null);

        var code = await Sut.Begin(Principal("google-1", "u001@ucb.edu.bo"), default);
        var first = await Sut.Exchange(code.Value, default);
        var replay = await Sut.Exchange(code.Value, default);

        Db.ChangeTracker.Clear();
        var stored = Db.Usuarios.Single(user => user.Carnet == "U001");
        stored.IdentidadExternaId.Should().Be("google-1");
        stored.EmailVerificado.Should().BeTrue();
        stored.TokenVerificacionHash.Should().BeNull();
        stored.TokenVerificacionExpira.Should().BeNull();
        first.Value.RequiereRegistro.Should().BeFalse();
        first.Value.Sesion!.Usuario.Carnet.Should().Be("U001");
        first.Value.Sesion.RefreshToken.Should().NotBeEmpty();
        replay.Status.Should().Be(ResultStatus.Unauthorized);
        replay.Errors.Should().ContainSingle("El acceso con la cuenta institucional expiró o ya fue utilizado");
    }

    [Test]
    public async Task Exchange_IdentityChangedAfterBegin_IsUnauthorized()
    {
        await SeedUser(identidadExternaId: null);
        var code = await Sut.Begin(Principal("google-1", "u001@ucb.edu.bo"), default);
        Db.ChangeTracker.Clear();
        Db.Usuarios.Single(user => user.Carnet == "U001").IdentidadExternaId = "google-2";
        await Db.SaveChangesAsync();

        var result = await Sut.Exchange(code.Value, default);

        result.Status.Should().Be(ResultStatus.Unauthorized);
        result.Errors.Should().ContainSingle("No se pudo vincular la cuenta institucional");
    }

    [TestCase("")]
    [TestCase("unknown-token")]
    public async Task Exchange_UnknownToken_IsUnauthorized(string token)
    {
        var result = await Sut.Exchange(token, default);

        result.Status.Should().Be(ResultStatus.Unauthorized);
    }

    [Test]
    public async Task Exchange_TooLongToken_IsUnauthorized()
    {
        var result = await Sut.Exchange(new string('x', 257), default);

        result.Status.Should().Be(ResultStatus.Unauthorized);
    }

    [Test]
    public async Task Registrar_WithExternalCode_CreatesVerifiedLinkedAccountOnce()
    {
        var code = (await Sut.Begin(Principal("google-1", "ana@ucb.edu.bo"), default)).Value;
        var registro = _provider.GetRequiredService<UsuarioRegistroService>();

        var created = await registro.Registrar(NewUser(code), false, false, default);
        var replay = await registro.Registrar(NewUser(code, "U002"), false, false, default);

        created.IsSuccess.Should().BeTrue();
        var stored = Db.Usuarios.Single(user => user.Carnet == "U001");
        stored.Email.Should().Be("ana@ucb.edu.bo");
        stored.EmailVerificado.Should().BeTrue();
        stored.IdentidadExternaId.Should().Be("google-1");
        replay.Status.Should().Be(ResultStatus.Unauthorized);
        replay.Errors.Should().ContainSingle("El registro con la cuenta institucional expiró o ya fue utilizado");
    }

    [Test]
    public async Task Registrar_WithLoginCode_IsUnauthorized()
    {
        await SeedUser(identidadExternaId: null);
        var code = (await Sut.Begin(Principal("google-1", "u001@ucb.edu.bo"), default)).Value;

        var result = await _provider.GetRequiredService<UsuarioRegistroService>()
            .Registrar(NewUser(code, "U002"), false, false, default);

        result.Status.Should().Be(ResultStatus.Unauthorized);
    }

    private async Task SeedUser(string? identidadExternaId)
    {
        Db.Usuarios.Add(new Usuario
        {
            Carnet = "U001",
            Nombre = "Ana",
            Email = "u001@ucb.edu.bo",
            Contrasena = "hash",
            IdCarrera = 1,
            EmailVerificado = false,
            IdentidadExternaId = identidadExternaId,
            TokenVerificacionHash = "pending",
            TokenVerificacionExpira = DateTime.UtcNow.AddHours(1),
        });
        await Db.SaveChangesAsync();
    }

    private static UsuarioDto NewUser(string code, string carnet = "U001") =>
        new()
        {
            Carnet = carnet,
            Nombre = "Ana",
            ApellidoPaterno = "Pérez",
            Email = "otro@ucb.edu.bo",
            IdCarrera = 1,
            AceptaTerminos = true,
            CodigoExterno = code,
        };

    private static ClaimsPrincipal Principal(
        string? id,
        string? email,
        string? name = null,
        string? givenName = null,
        string? surname = null
    )
    {
        var claims = new List<Claim>();
        Add(claims, ClaimTypes.NameIdentifier, id);
        Add(claims, ClaimTypes.Email, email);
        Add(claims, ClaimTypes.Name, name);
        Add(claims, ClaimTypes.GivenName, givenName);
        Add(claims, ClaimTypes.Surname, surname);
        return new ClaimsPrincipal(new ClaimsIdentity(claims, "external"));
    }

    private static void Add(List<Claim> claims, string type, string? value)
    {
        if (value != null)
            claims.Add(new Claim(type, value));
    }
}
