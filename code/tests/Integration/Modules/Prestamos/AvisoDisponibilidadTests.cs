using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using UCB_Hold.Server.Modules.Notificaciones.Application;
using UCB_Hold.Server.Modules.Prestamos.Api;
using UCB_Hold.Server.Modules.Prestamos.Application;
using UCB_Hold.Server.Modules.Prestamos.Domain;
using UCB_Hold.Server.Shared.Kernel;
using UCB_Hold.Server.Shared.Persistence;
using UCB_Hold.Tests.Helpers;
using static UCB_Hold.Tests.Helpers.PrestamosTestData;

namespace UCB_Hold.Tests.Integration.Modules.Prestamos;

[TestFixture]
internal class AvisoDisponibilidadTests : ServiceTest<IServiceProvider>
{
    protected override IServiceProvider CreateService(ApplicationDbContext db) =>
        PrestamosTestHost.Build(db, Cache, PrestamosTestHost.DataProtector());

    [SetUp]
    public Task Seed() => SeedCatalog(Db);

    [Test]
    public async Task Create_WithoutGroupOrDate_ReturnsError() =>
        Errors(await Create(new AvisoDisponibilidadDto { IdGrupoEquipo = GrupoId }))
            .Should().Contain("Grupo y fecha/hora requeridos");

    [Test]
    public async Task Create_InThePast_ReturnsError() =>
        Errors(await Create(new AvisoDisponibilidadDto { IdGrupoEquipo = GrupoId, Fecha = DateTime.UtcNow.AddHours(-1) }))
            .Should().Contain("La fecha y hora del aviso debe ser futura");

    [Test]
    public async Task Create_OutsideServiceHours_ReturnsError() =>
        Errors(await Create(new AvisoDisponibilidadDto { IdGrupoEquipo = GrupoId, Fecha = LunesNueveAm.AddHours(12) }))
            .Should().Contain(error => error.Contains("horario de atención autorizado"));

    [Test]
    public async Task Create_StoresAPendingWatchWithDefaultQuantity()
    {
        (await Create(new AvisoDisponibilidadDto { IdGrupoEquipo = GrupoId, Fecha = LunesNueveAm }))
            .Should().BeOfType<OkObjectResult>();

        var watch = await Db.AvisosDisponibilidad.SingleAsync();
        watch.Should().BeEquivalentTo(new { CarnetUsuario = Carnet, IdGrupoEquipo = GrupoId, Fecha = LunesNueveAm, Cantidad = 1, Notificado = false });
    }

    [Test]
    public async Task Execute_NotifiesAvailableWatchesOnce()
    {
        Db.AvisosDisponibilidad.AddRange(
            new AvisoDisponibilidad { CarnetUsuario = Carnet, IdGrupoEquipo = GrupoId, Fecha = LunesNueveAm },
            new AvisoDisponibilidad { CarnetUsuario = OtroCarnet, IdGrupoEquipo = GrupoId, Fecha = LunesNueveAm.AddHours(12) }
        );
        await Db.SaveChangesAsync();

        await Execute();
        await Execute();

        Db.Notificaciones.Where(item => item.Tipo == nameof(TipoNotificacion.DisponibilidadLiberada))
            .Select(item => item.CarnetUsuario).Should().Equal(Carnet);
        (await Db.AvisosDisponibilidad.AsNoTracking().Where(item => item.Notificado).Select(item => item.CarnetUsuario).ToListAsync())
            .Should().Equal(Carnet);
    }

    [Test]
    public async Task Execute_SendsTheReturnReminderOnlyOnce()
    {
        var now = DateTime.UtcNow;
        var dueSoon = await SeedLoan(Db, EstadoPrestamo.Activo, now.AddHours(-1), now.AddMinutes(10), 1);
        await SeedLoan(Db, EstadoPrestamo.Activo, now.AddHours(-1), now.AddHours(5), 2);

        await Execute();
        await Execute();

        Db.Notificaciones.Count(item => item.Tipo == nameof(TipoNotificacion.RecordatorioDevolucion)).Should().Be(1);
        (await Db.Prestamos.AsNoTracking().Where(loan => loan.RecordatorioEnviado).Select(loan => loan.Id).ToListAsync())
            .Should().Equal(dueSoon.Id);
    }

    private Task Execute() => Sut.GetRequiredService<EstadoPrestamoService>().Execute();

    private async Task<IActionResult> Create(AvisoDisponibilidadDto dto) =>
        await Controller<AvisoDisponibilidadController>(Sut, Carnet).Create(dto);

    private static IEnumerable<string> Errors(IActionResult result) =>
        ((Response<object>)result.Should().BeOfType<BadRequestObjectResult>().Subject.Value!).Errors!;
}
