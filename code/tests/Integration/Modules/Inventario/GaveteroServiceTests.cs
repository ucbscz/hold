using Ardalis.Result;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using UCB_Hold.Server.Modules.Inventario.Application;
using UCB_Hold.Server.Modules.Inventario.Domain;
using UCB_Hold.Server.Shared.Persistence;
using UCB_Hold.Tests.Helpers;

namespace UCB_Hold.Tests.Integration.Modules.Inventario;

[TestFixture]
internal class GaveteroServiceTests : ServiceTest<GaveteroService>
{
    protected override GaveteroService CreateService(ApplicationDbContext db) =>
        InventarioTestHost.Build(db).GetRequiredService<GaveteroService>();

    [SetUp]
    public async Task Seed()
    {
        Db.Muebles.AddRange(new Mueble { Id = 1, Nombre = "Armario A" }, new Mueble { Id = 2, Nombre = "Armario B" });
        await Db.SaveChangesAsync();
    }

    [Test]
    public async Task Create_AssignsFurnitureByNameAndCountsDrawers()
    {
        var result = await Sut.Create(new GaveteroDto { Nombre = "G1", NombreMueble = "Armario A" });

        result.IsSuccess.Should().BeTrue();
        Db.ChangeTracker.Clear();
        (await Db.Gaveteros.SingleAsync()).IdMueble.Should().Be(1);
        (await Db.Muebles.SingleAsync(m => m.Id == 1)).NumeroGaveteros.Should().Be(1);
        Db.AuditLogs.Should().Contain(log => log.Entidad == nameof(Gavetero) && log.Accion == "Crear");
    }

    [Test]
    public async Task Create_UnknownFurniture_ReturnsValidationError()
    {
        var result = await Sut.Create(new GaveteroDto { Nombre = "G1", NombreMueble = "No existe" });

        result.Status.Should().Be(ResultStatus.Invalid);
        result.ValidationErrors.Select(error => error.ErrorMessage).Should().Contain("Mueble no existe");
    }

    [Test]
    public async Task Update_MovingDrawer_RecountsBothFurniture()
    {
        var created = await Sut.Create(new GaveteroDto { Nombre = "G1", NombreMueble = "Armario A" });

        var result = await NewSut().Update(created.Value.Id!.Value, new GaveteroDto { Nombre = "G1", NombreMueble = "Armario B" });

        result.IsSuccess.Should().BeTrue();
        Db.ChangeTracker.Clear();
        (await Db.Muebles.SingleAsync(m => m.Id == 1)).NumeroGaveteros.Should().Be(0);
        (await Db.Muebles.SingleAsync(m => m.Id == 2)).NumeroGaveteros.Should().Be(1);
        Db.AuditLogs.Should().Contain(log => log.Accion == "Editar" && log.Detalle != null);
    }

    [Test]
    public async Task Update_InvalidDto_ReturnsValidationError()
    {
        var result = await Sut.Update(1, new GaveteroDto { NombreMueble = "Armario A" });

        result.ValidationErrors.Select(error => error.ErrorMessage).Should().Contain("Nombre requerido");
    }

    [Test]
    public async Task Delete_RecountsFurnitureAndListsByFurniture()
    {
        var created = await Sut.Create(new GaveteroDto { Nombre = "G1", NombreMueble = "Armario A" });
        (await Sut.GetByMueble(1)).Value.Should().ContainSingle();

        var result = await NewSut().Delete(created.Value.Id!.Value);

        result.IsSuccess.Should().BeTrue();
        Db.ChangeTracker.Clear();
        (await Db.Muebles.SingleAsync(m => m.Id == 1)).NumeroGaveteros.Should().Be(0);
        (await Sut.Delete(99)).Status.Should().Be(ResultStatus.NotFound);
    }
}
