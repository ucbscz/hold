using Ardalis.Result;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.AspNetCore.DataProtection;
using System.Text.Json;
using UCB_Hold.Tests.Helpers;
using UCB_Hold.Server.Modules.Configuracion.Api;
using UCB_Hold.Server.Modules.Configuracion.Application;
using UCB_Hold.Server.Modules.Configuracion.Infrastructure;
using UCB_Hold.Server.Modules.Usuarios.Domain;
using UCB_Hold.Server.Modules.Usuarios.Infrastructure;
using UCB_Hold.Server.Shared.Caching;
using UCB_Hold.Server.Shared.Persistence;
using UCB_Hold.Server.Shared.Security;

namespace UCB_Hold.Tests.Integration.Modules.Configuracion;

[TestFixture]
internal class ConfiguracionServiceTests
{
    private const string Firma = "data:image/png;base64,iVBORw0KGgpwcmltZXJh";
    private const string OtraFirma = "data:image/png;base64,iVBORw0KGgpzZWd1bmRh";

    private ApplicationDbContext _db = null!;
    private ConfiguracionService _service = null!;

    [SetUp]
    public async Task SetUp()
    {
        _db = (await TestDatabase.Create()).NewContext();
        _db.Usuarios.AddRange(
            new Usuario { IdCarrera = 1, Carnet = "1111111", Email = "1111111@ucb.edu.bo", Nombre = "Ana", ApellidoPaterno = "Perez", Rol = TipoUsuario.Administrador },
            new Usuario { IdCarrera = 1, Carnet = "2222222", Email = "2222222@ucb.edu.bo", Nombre = "Luis", ApellidoPaterno = "Lopez", Rol = TipoUsuario.Docente },
            new Usuario { IdCarrera = 1, Carnet = "3333333", Email = "3333333@ucb.edu.bo", Nombre = "Bloqueado", Bloqueado = true },
            new Usuario { IdCarrera = 1, Carnet = "4444444", Email = "4444444@ucb.edu.bo", Nombre = "Eliminado", EstadoEliminado = true }
        );
        _db.SaveChanges();

        IDistributedCache distributedCache = new MemoryDistributedCache(
            Options.Create(new MemoryDistributedCacheOptions())
        );
        var cache = new CacheRepository(
            distributedCache,
            NullLogger<CacheRepository>.Instance
        );
        var repository = new ConfiguracionRepository(_db, cache);
        var mapper = new ConfiguracionMapper();
        var sensitiveData = new SensitiveDataProtector(
            new EphemeralDataProtectionProvider(),
            TestBranding.DataProtectionOptions,
            NullLogger<SensitiveDataProtector>.Instance
        );
        _service = new ConfiguracionService(
            repository,
            new ResponsablesConfiguracion(new UsuariosHabilitadosRepository(_db)),
            new ConfiguracionValidator(),
            mapper,
            sensitiveData
        );
    }

    [TearDown]
    public void TearDown() => _db.Dispose();

    [Test]
    public async Task UpdateConfiguracion_PersistsChangesAndInvalidatesCache()
    {
        var current = await _service.GetConfiguracion();
        current.MontoMinimoContrato += 25;
        current.HorarioFinMinutos = 17 * 60;
        current.NombreJefeCarrera = "Jefe actualizado";
        current.CarnetJefeCarrera = "2222222";
        current.FirmaJefeCarreraBase64 = OtraFirma;

        var result = await _service.UpdateConfiguracion(current);
        var reloaded = await _service.GetConfiguracion();

        result.IsSuccess.Should().BeTrue();
        reloaded.MontoMinimoContrato.Should().Be(current.MontoMinimoContrato);
        reloaded.HorarioFinMinutos.Should().Be(17 * 60);
        reloaded.NombreJefeCarrera.Should().Be("Luis Lopez");
        reloaded.CarnetJefeCarrera.Should().Be("2222222");
        reloaded.FirmaJefeCarreraBase64.Should().Be(OtraFirma);
        _db.ConfiguracionesSistema.Single().FirmaJefeCarreraBase64
            .Should().StartWith(TestBranding.DataProtection.TextMarker);
    }

    [Test]
    public async Task DefaultResponsable_IsGeneralAdministrator_WithoutBorrowingLegacySignature()
    {
        var config = await _service.GetConfiguracion();
        config.CarnetJefeCarrera.Should().Be("1111111");
        config.NombreJefeCarrera.Should().Be("Ana Perez");
        config.FirmaJefeCarreraBase64.Should().BeEmpty();
    }

    [TestCase("9999999")]
    [TestCase("3333333")]
    [TestCase("4444444")]
    public async Task Update_RejectsUnavailableUsers(string carnet)
    {
        var dto = await _service.GetConfiguracion();
        dto.CarnetJefeCarrera = carnet;
        dto.FirmaJefeCarreraBase64 = Firma;
        (await _service.UpdateConfiguracion(dto)).Status.Should().Be(Ardalis.Result.ResultStatus.Invalid);
    }

    [TestCase("firma")]
    [TestCase("data:text/html;base64,PHNjcmlwdD4=")]
    [TestCase("data:image/png;base64,PHNjcmlwdD4=")]
    public async Task Update_RejectsSignatureThatIsNotAnImage(string firma)
    {
        var dto = await _service.GetConfiguracion();
        dto.FirmaJefeCarreraBase64 = firma;
        (await _service.UpdateConfiguracion(dto)).Status.Should().Be(Ardalis.Result.ResultStatus.Invalid);
    }

    [Test]
    public async Task Search_IsLimitedAndMatchesMultipleNameParts()
    {
        for (var i = 0; i < 40; i++)
            _db.Usuarios.Add(new Usuario { IdCarrera = 1, Carnet = $"user{i}", Email = $"user{i}@ucb.edu.bo", Nombre = "Ana", ApellidoPaterno = "Perez" });
        await _db.SaveChangesAsync();
        var users = (await _service.BuscarResponsables("PEREZ ana", CancellationToken.None)).Value;
        users.Should().HaveCount(30);
        users.Should().OnlyContain(u => u.Nombre == "Ana Perez");
        (await _service.BuscarResponsables("Bloqueado", CancellationToken.None)).Value.Should().BeEmpty();
        (await _service.BuscarResponsables("Eliminado", CancellationToken.None)).Value.Should().BeEmpty();
    }

    [Test]
    public async Task Search_RejectsTooLongQuery()
    {
        var result = await _service.BuscarResponsables(new string('a', 101), CancellationToken.None);

        result.Status.Should().Be(ResultStatus.Invalid);
    }

    [Test]
    public async Task Reassignment_RequiresNewSignature_AndNameComesFromUser()
    {
        var dto = await _service.GetConfiguracion();
        dto.FirmaJefeCarreraBase64 = Firma;
        (await _service.UpdateConfiguracion(dto)).IsSuccess.Should().BeTrue();
        dto.CarnetJefeCarrera = "2222222";
        (await _service.UpdateConfiguracion(dto)).Status.Should().Be(Ardalis.Result.ResultStatus.Invalid);
        (await _service.GetConfiguracion()).CarnetJefeCarrera.Should().Be("1111111");
    }

    [Test]
    public async Task Update_RejectsDailyHoursShorterThanMinimumReservation()
    {
        var dto = await _service.GetConfiguracion();
        dto.FirmaJefeCarreraBase64 = Firma;
        dto.TiempoMinimoReservaMinutos = 60;
        dto.Horarios = new List<HorarioAtencionDto> { new() { DiaSemana = 1, Abierto = true, InicioMinutos = 480, FinMinutos = 510 } };
        (await _service.UpdateConfiguracion(dto)).Status.Should().Be(Ardalis.Result.ResultStatus.Invalid);
    }

    [Test]
    public async Task Update_RejectsRepeatedDays()
    {
        var dto = await _service.GetConfiguracion();
        dto.FirmaJefeCarreraBase64 = Firma;
        dto.Horarios = [new() { DiaSemana = 1 }, new() { DiaSemana = 1 }];
        (await _service.UpdateConfiguracion(dto)).Status.Should().Be(ResultStatus.Invalid);
    }

    [Test]
    public async Task Update_AcceptsClosedDaysAndDateExceptions()
    {
        var dto = await _service.GetConfiguracion();
        dto.FirmaJefeCarreraBase64 = Firma;
        dto.Horarios =
        [
            new() { DiaSemana = 0, Abierto = false, InicioMinutos = 0, FinMinutos = 0 },
            new() { DiaSemana = 1, Fecha = new DateOnly(2026, 1, 5) },
            new() { DiaSemana = 1 },
        ];
        (await _service.UpdateConfiguracion(dto)).IsSuccess.Should().BeTrue();
    }

    [Test]
    public async Task Get_ExposesResponsibleIdentityToRoot()
    {
        var stored = await _service.GetConfiguracion();
        stored.FirmaJefeCarreraBase64 = Firma;
        (await _service.UpdateConfiguracion(stored)).IsSuccess.Should().BeTrue();
        var controller = new ConfiguracionController(_service)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity(
                        new[] { new Claim(ClaimTypes.Role, "administrador") }))
                }
            }
        };
        var result = (OkObjectResult)await controller.Get(CancellationToken.None);
        var config = (ConfiguracionDto)result.Value!;
        config.CarnetJefeCarrera.Should().Be("1111111");
        config.NombreJefeCarrera.Should().Be("Ana Perez");
        config.FirmaJefeCarreraBase64.Should().Be(Firma);
        controller.Response.Headers.CacheControl.ToString().Should().Be("no-store");
    }

    [Test]
    public async Task Get_AnonymousResponseHasNoResponsibleIdentityFields()
    {
        var controller = new ConfiguracionController(_service)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext()
            }
        };

        var result = (OkObjectResult)await controller.Get(CancellationToken.None);
        result.Value.Should().BeOfType<ConfiguracionPublicaDto>();
        var json = JsonSerializer.Serialize(result.Value);
        json.Should().NotContain("CarnetJefeCarrera");
        json.Should().NotContain("NombreJefeCarrera");
        json.Should().NotContain("FirmaJefeCarreraBase64");
        controller.Response.Headers.CacheControl.ToString().Should().Be("no-store");
    }
}
