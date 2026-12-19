using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using UCB_Hold.Server.Modules.Auditoria.Application;
using UCB_Hold.Server.Modules.Inventario.Application;
using UCB_Hold.Server.Modules.Inventario.Domain;
using UCB_Hold.Server.Modules.Notificaciones.Application;
using UCB_Hold.Server.Modules.Prestamos.Api;
using UCB_Hold.Server.Modules.Prestamos.Application;
using UCB_Hold.Server.Modules.Prestamos.Application.State;
using UCB_Hold.Server.Modules.Prestamos.Domain;
using UCB_Hold.Server.Shared.Kernel;
using UCB_Hold.Server.Shared.Persistence;
using UCB_Hold.Tests.Helpers;
using static UCB_Hold.Tests.Helpers.PrestamosTestData;

namespace UCB_Hold.Tests.Integration.Modules.Prestamos;

[TestFixture]
internal class PrestamoControllerTests : ServiceTest<IServiceProvider>
{
    protected override IServiceProvider CreateService(ApplicationDbContext db) =>
        PrestamosTestHost.Build(db, Cache, PrestamosTestHost.DataProtector());

    [SetUp]
    public Task Seed() => SeedCatalog(Db);

    [Test]
    public async Task GetAll_Admin_FiltersByCarnetAndState()
    {
        var own = await SeedLoan(Db, EstadoPrestamo.Pendiente, LunesNueveAm, LunesNueveAm.AddHours(2), 1);
        await SeedLoan(Db, EstadoPrestamo.Activo, LunesNueveAm, LunesNueveAm.AddHours(2), 2);

        var result = await Admin().GetAll(Carnet, PrestamoState.ToText(EstadoPrestamo.Pendiente));

        Loans(result).Select(loan => loan.Id).Should().Equal(own.Id);
    }

    [Test]
    public async Task GetAll_Student_OnlySeesOwnLoans()
    {
        var own = await SeedLoan(Db, EstadoPrestamo.Pendiente, LunesNueveAm, LunesNueveAm.AddHours(2), 1);

        Loans(await Student(OtroCarnet).GetAll()).Should().BeEmpty();
        Loans(await Student(Carnet).GetAll(carnet: OtroCarnet)).Select(loan => loan.Id).Should().Equal(own.Id);
    }

    [Test]
    public async Task GetAll_UnknownState_ReturnsError() =>
        Errors(await Admin().GetAll(estado: "desconocido")).Should().Contain("Estado préstamo no válido");

    [Test]
    public async Task UpdateObservation_StoresTrimmedTextAndAudits()
    {
        var loan = await SeedLoan(Db, EstadoPrestamo.Pendiente, LunesNueveAm, LunesNueveAm.AddHours(2), 1);

        var result = await Admin().UpdateObservation(loan.Id, new PrestamoDto { Observacion = "  revisar  " }, default);

        result.Should().BeOfType<OkObjectResult>();
        (await Db.Prestamos.AsNoTracking().SingleAsync()).Observacion.Should().Be("revisar");
        Db.AuditLogs.Should().ContainSingle(log => log.Accion == AuditAccion.Editar.ToString()
            && log.Entidad == nameof(Prestamo));
    }

    [Test]
    public async Task UpdateObservation_TooLongOrMissingLoan_IsRejected()
    {
        var loan = await SeedLoan(Db, EstadoPrestamo.Pendiente, LunesNueveAm, LunesNueveAm.AddHours(2), 1);

        Errors(await Admin().UpdateObservation(loan.Id, new PrestamoDto { Observacion = new string('x', 1025) }, default))
            .Should().Contain("La observación no puede superar 1024 caracteres");
        (await Admin().UpdateObservation(999, new PrestamoDto { Observacion = "x" }, default))
            .Should().BeOfType<NotFoundObjectResult>();
    }

    [Test]
    public async Task UpdateStatus_StudentCancelsOwnPendingLoan()
    {
        var loan = await SeedLoan(Db, EstadoPrestamo.Pendiente, LunesNueveAm, LunesNueveAm.AddHours(2), 1);

        var result = await Student(Carnet).UpdateStatus(loan.Id, Status(EstadoPrestamo.Cancelado), default);

        result.Should().BeOfType<OkObjectResult>();
        (await Db.Prestamos.AsNoTracking().SingleAsync()).EstadoPrestamo.Should().Be(EstadoPrestamo.Cancelado);
    }

    [Test]
    public async Task UpdateStatus_StudentCannotCancelActiveLoanNorApprove()
    {
        var loan = await SeedLoan(Db, EstadoPrestamo.Activo, LunesNueveAm, LunesNueveAm.AddHours(2), 1);

        Errors(await Student(Carnet).UpdateStatus(loan.Id, Status(EstadoPrestamo.Cancelado), default))
            .Should().Contain("Solo puedes cancelar préstamos pendientes o aprobados");
        (await Student(Carnet).UpdateStatus(loan.Id, Status(EstadoPrestamo.Aprobado), default))
            .Should().BeOfType<ObjectResult>().Which.StatusCode.Should().Be(403);
    }

    [Test]
    public async Task UpdateStatus_FinalizeWithInoperableEquipment_MarksItAndNotifiesTheUser()
    {
        var loan = await SeedLoan(Db, EstadoPrestamo.Activo, LunesNueveAm, LunesNueveAm.AddHours(2), 1, 2);
        var request = Returned(EstadoPrestamo.Finalizado, (1, EstadoEquipoNombre.Inoperativo), (2, EstadoEquipoNombre.Operativo));

        (await Admin().UpdateStatus(loan.Id, request, default)).Should().BeOfType<OkObjectResult>();

        (await Db.Equipos.AsNoTracking().SingleAsync(item => item.Id == 1)).EstadoEquipo.Should().Be(EstadoEquipo.Inoperativo);
        Notification().Contenido.Should().Be($"Se ha marcado Grupo Test {Label(1)} como inoperativo en tu préstamo.");
    }

    [Test]
    public async Task UpdateStatus_FinalizeWithObservedEquipment_ListsEveryAffectedItem()
    {
        var loan = await SeedLoan(Db, EstadoPrestamo.Activo, LunesNueveAm, LunesNueveAm.AddHours(2), 1, 2);
        var parcial = EstadoEquipoNombre.ParcialmenteOperativo;

        await Admin().UpdateStatus(loan.Id, Returned(EstadoPrestamo.Finalizado, (1, parcial), (2, parcial)), default);

        Notification().Contenido.Should().Be(
            $"Se han marcado estos equipos como con observación en tu préstamo: Grupo Test {Label(1)}, Grupo Test {Label(2)}."
        );
    }

    private PrestamoController Admin() => Controller<PrestamoController>(Sut, AdminCarnet, AdminRole);

    private PrestamoController Student(string carnet) => Controller<PrestamoController>(Sut, carnet);

    private string Label(int code) => Sut.GetRequiredService<EquipmentLabels>().InternalCode(code);

    private Server.Modules.Notificaciones.Domain.Notificacion Notification() =>
        Db.Notificaciones.AsNoTracking().Single(item => item.Tipo == nameof(TipoNotificacion.EquipoObservacion));

    private static PrestamoDto Status(EstadoPrestamo estado) => new() { EstadoPrestamo = PrestamoState.ToText(estado) };

    private static PrestamoDto Returned(EstadoPrestamo estado, params (int Code, string State)[] items)
    {
        var request = Status(estado);
        request.EquiposRetorno = items
            .Select(item => new PrestamoDto { CodigoImt = item.Code.ToString(), EstadoEquipo = item.State })
            .ToList();
        return request;
    }

    private static List<PrestamoDto> Loans(IActionResult result) =>
        ((Response<List<PrestamoDto>>)result.Should().BeOfType<OkObjectResult>().Subject.Value!).Value!;

    private static IEnumerable<string> Errors(IActionResult result) =>
        ((Response<object>)result.Should().BeOfType<BadRequestObjectResult>().Subject.Value!).Errors!;
}
