using Ardalis.Result;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using UCB_Hold.Server.Modules.Inventario.Domain;
using UCB_Hold.Server.Modules.Mantenimientos.Application;
using UCB_Hold.Server.Modules.Mantenimientos.Domain;
using UCB_Hold.Server.Modules.Prestamos.Domain;
using UCB_Hold.Server.Shared.Persistence;
using UCB_Hold.Tests.Helpers;
using UCB_Hold.Server.Modules.Usuarios.Domain;

namespace UCB_Hold.Tests.Integration.Modules.Mantenimientos;

[TestFixture]
internal class MantenimientoServiceTests : ServiceTest<IServiceProvider>
{
    private static readonly DateTime Start = DateTime.UtcNow.AddDays(1);
    private static readonly DateTime End = Start.AddHours(2);

    protected override IServiceProvider CreateService(ApplicationDbContext db) => InventarioTestHost.Build(db);

    private MantenimientoService Service => Sut.GetRequiredService<MantenimientoService>();

    [SetUp]
    public async Task Seed()
    {
        Db.EmpresasMantenimiento.Add(new EmpresaMantenimiento { Id = 1, Nombre = "TechFix" });
        Db.Categorias.Add(new Categoria { Id = 1, Nombre = "General" });
        Db.GruposEquipos.Add(new GrupoEquipo { IdCategoria = 1, Id = 1, Nombre = "Osciloscopio", Modelo = "M", Marca = "B" });
        Db.Equipos.Add(new Equipo { Id = 10, CodigoImt = 123, IdGrupoEquipo = 1, FechaIngresoEquipo = DateOnly.FromDateTime(DateTime.Today) });
        await Db.SaveChangesAsync();
    }

    [Test]
    public async Task Create_AddsDetallesForKnownEquipment()
    {
        var result = await Service.Create(Dto(codigos: [123, 999]));

        result.IsSuccess.Should().BeTrue();
        var detalles = await Db.DetallesMantenimientos.ToListAsync();
        detalles.Should().HaveCount(1);
        detalles.First().IdEquipo.Should().Be(10);
        detalles.First().TipoMantenimiento.Should().Be("Preventivo");
        Db.AuditLogs.Should().Contain(log => log.Entidad == nameof(Mantenimiento) && log.Accion == "Crear");
    }

    [Test]
    public async Task Create_ResolvesEmpresaByName()
    {
        var dto = Dto();
        dto.IdEmpresa = null;
        dto.NombreEmpresaMantenimiento = "TechFix";

        var result = await Service.Create(dto);

        result.IsSuccess.Should().BeTrue();
        Db.Mantenimientos.Single().IdEmpresa.Should().Be(1);
    }

    [Test]
    public async Task Create_InvalidEmpresa_ReturnsValidationError()
    {
        var dto = Dto();
        dto.IdEmpresa = 99;

        var result = await Service.Create(dto);

        result.Status.Should().Be(ResultStatus.Invalid);
        result.ValidationErrors.Select(error => error.ErrorMessage).Should().Contain("Empresa mantenimiento no existe");
    }

    [Test]
    public async Task Create_OverlappingMaintenance_ReturnsScheduleError()
    {
        await Service.Create(Dto());

        var result = await Service.Create(Dto());

        result.Status.Should().Be(ResultStatus.Error);
        result.Errors.Should().Contain("Uno o más equipos ya están reservados o en mantenimiento durante ese horario");
    }

    [Test]
    public async Task HayConflicto_PendingLoanForEquipment_ReturnsFalse()
    {
        await AddLoan(EstadoPrestamo.Pendiente);

        var result = await Sut.GetRequiredService<EquiposDeMantenimiento>().HayConflicto(Dto(), null);

        result.Should().BeFalse();
    }

    [Test]
    public async Task HayConflicto_LoanInTheEveningOfTheMaintenanceDay_ReturnsTrue()
    {
        var medianocheLocal = new DateTime(2030, 1, 7, 4, 0, 0, DateTimeKind.Utc);
        await AddLoan(EstadoPrestamo.Aprobado, medianocheLocal.AddHours(21), medianocheLocal.AddHours(22));
        var dto = Dto();
        dto.FechaMantenimiento = medianocheLocal;
        dto.FechaFinalMantenimiento = medianocheLocal;

        var result = await Sut.GetRequiredService<EquiposDeMantenimiento>().HayConflicto(dto, null);

        result.Should().BeTrue();
    }

    [Test]
    public async Task HayConflicto_ApprovedLoanForEquipment_ReturnsTrue()
    {
        await AddLoan(EstadoPrestamo.Aprobado);

        var result = await Sut.GetRequiredService<EquiposDeMantenimiento>().HayConflicto(Dto(), null);

        result.Should().BeTrue();
    }

    [Test]
    public async Task HayConflicto_WithoutEquipmentOrDates_ReturnsFalse()
    {
        var equipos = Sut.GetRequiredService<EquiposDeMantenimiento>();

        (await equipos.HayConflicto(Dto(codigos: []), null)).Should().BeFalse();
        (await equipos.HayConflicto(new MantenimientoDto { CodigoImt = [123] }, null)).Should().BeFalse();
    }

    [Test]
    public async Task Update_ReplacesDetallesAndAuditsChanges()
    {
        var created = await Service.Create(Dto());
        var dto = Dto(codigos: [123]);
        dto.TiposMantenimiento = ["Correctivo"];
        dto.Costo = 250;

        var result = await Service.Update(created.Value.Id!.Value, dto);

        result.IsSuccess.Should().BeTrue();
        result.Value.Costo.Should().Be(250);
        (await Db.DetallesMantenimientos.SingleAsync()).TipoMantenimiento.Should().Be("Correctivo");
        Db.AuditLogs.Should().Contain(log => log.Accion == "Editar" && log.Detalle != null);
    }

    [Test]
    public async Task Update_UnknownMaintenance_ReturnsNotFound()
    {
        var result = await Service.Update(99, Dto());

        result.Status.Should().Be(ResultStatus.NotFound);
    }

    [Test]
    public async Task Update_InvalidDates_ReturnsValidationError()
    {
        var dto = Dto();
        dto.FechaFinalMantenimiento = Start.AddHours(-1);

        var result = await Service.Update(1, dto);

        result.ValidationErrors.Select(error => error.ErrorMessage).Should().Contain("Fecha inicio no puede ser posterior a fecha final");
    }

    [Test]
    public async Task Delete_ExistingMaintenance_SoftDeletes()
    {
        var created = await Service.Create(Dto());

        var result = await Service.Delete(created.Value.Id!.Value);

        result.IsSuccess.Should().BeTrue();
        Db.Mantenimientos.Should().BeEmpty();
    }

    [Test]
    public async Task EstadoJob_TracksTheActiveMaintenanceWindow()
    {
        var hoy = DateTime.UtcNow.Date;
        var maintenance = new Mantenimiento { Id = 5, IdEmpresa = 1, FechaMantenimiento = hoy, FechaFinalMantenimiento = hoy };
        Db.Mantenimientos.Add(maintenance);
        Db.DetallesMantenimientos.Add(new DetalleMantenimiento { IdEquipo = 10, IdMantenimiento = 5 });
        await Db.SaveChangesAsync();
        var job = Sut.GetRequiredService<EstadoMantenimientoService>();

        await job.Execute(CancellationToken.None);
        (await Db.Equipos.AsNoTracking().SingleAsync()).EstadoEquipo.Should().Be(EstadoEquipo.EnMantenimiento);

        maintenance.FechaMantenimiento = hoy.AddDays(-2);
        maintenance.FechaFinalMantenimiento = hoy.AddDays(-1);
        await Db.SaveChangesAsync();
        await job.Execute(CancellationToken.None);
        (await Db.Equipos.AsNoTracking().SingleAsync()).EstadoEquipo.Should().Be(EstadoEquipo.Operativo);
        Db.AuditLogs.Select(log => log.Detalle).Should().Contain(
        [
            $"Equipo {TestBranding.Labels.InternalCode(123)} ingresó automáticamente a mantenimiento",
            $"Equipo {TestBranding.Labels.InternalCode(123)} finalizó su mantenimiento y volvió a operativo",
        ]);
    }

    [Test]
    public async Task GetAll_IncludesEquipmentSummary()
    {
        await Service.Create(Dto());

        var result = await Service.GetAll();

        var row = result.Value.Single();
        row.CodigoImtEquipo.Should().Be("123");
        row.NombreGrupoEquipo.Should().Be("Osciloscopio");
        row.NombreEmpresaMantenimiento.Should().Be("TechFix");
    }

    private async Task AddLoan(EstadoPrestamo estado, DateTime? inicio = null, DateTime? fin = null)
    {
        Db.Usuarios.Add(new Usuario { Carnet = "U001", Email = "u001@ucb.edu.bo", IdCarrera = 1 });
        var loan = new Prestamo
        {
            Carnet = "U001",
            EstadoPrestamo = estado,
            FechaSolicitud = DateTime.UtcNow,
            FechaPrestamoEsperada = inicio ?? Start,
            FechaDevolucionEsperada = fin ?? End,
        };
        Db.Prestamos.Add(loan);
        await Db.SaveChangesAsync();
        Db.DetallesPrestamos.Add(new DetallePrestamo { IdPrestamo = loan.Id, IdGrupoEquipo = 1, IdEquipo = 10 });
        await Db.SaveChangesAsync();
    }

    private static MantenimientoDto Dto(int[]? codigos = null) =>
        new()
        {
            IdEmpresa = 1,
            FechaMantenimiento = Start,
            FechaFinalMantenimiento = End,
            Costo = 100,
            CodigoImt = codigos ?? [123],
            TiposMantenimiento = ["Preventivo", "Correctivo"],
            DescripcionesEquipo = ["Limpio"],
        };
}
