using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using UCB_Hold.Server.Modules.Mantenimientos.Application;
using UCB_Hold.Server.Modules.Mantenimientos.Domain;
using UCB_Hold.Server.Modules.Mantenimientos.Infrastructure;
using UCB_Hold.Server.Shared.Persistence;
using UCB_Hold.Server.Modules.Inventario.Infrastructure;
using UCB_Hold.Tests.Helpers;

namespace UCB_Hold.Tests.Unit.Modules.Mantenimientos;

[TestFixture]
public class MantenimientoRepositoryTests
{
    private ApplicationDbContext _dbContext = null!;
    private MantenimientoRepository _repository = null!;
    private MantenimientoMapper _mapper = null!;

    [SetUp]
    public async Task SetUp()
    {
        _dbContext = (await TestDatabase.Create()).NewContext();
        _mapper = new MantenimientoMapper();
        _repository = new MantenimientoRepository(_dbContext, _mapper, new EquipoConsultas(_dbContext), TestBranding.Clock);
    }

    [TearDown]
    public void TearDown()
    {
        _dbContext.Dispose();
    }

    [Test]
    public async Task EquiposEnMantenimiento_UsesTheRegionCalendarDay()
    {
        await TestCatalog.SeedEquipo(_dbContext);
        var dia = new DateTime(2030, 1, 7);
        _dbContext.EmpresasMantenimiento.Add(new EmpresaMantenimiento { Id = 1, Nombre = "TechFix" });
        _dbContext.Mantenimientos.Add(new Mantenimiento { Id = 1, IdEmpresa = 1, FechaMantenimiento = dia, FechaFinalMantenimiento = dia });
        _dbContext.DetallesMantenimientos.Add(new DetalleMantenimiento { IdMantenimiento = 1, IdEquipo = TestCatalog.EquipoId });
        await _dbContext.SaveChangesAsync();

        var nocheDelDia = new DateTime(2030, 1, 8, 2, 0, 0, DateTimeKind.Utc);
        var nocheAnterior = new DateTime(2030, 1, 7, 3, 0, 0, DateTimeKind.Utc);

        (await _repository.EquiposEnMantenimiento(nocheDelDia, CancellationToken.None)).Should().Equal(TestCatalog.EquipoId);
        (await _repository.EquiposEnMantenimiento(nocheAnterior, CancellationToken.None)).Should().BeEmpty();
    }

    [Test]
    public async Task GetAll_ReturnsJoinedData()
    {
        var empresa = new EmpresaMantenimiento { Id = 1, Nombre = "TechFix", EstadoEliminado = false };
        var mantenimiento = new Mantenimiento { Id = 1, IdEmpresa = 1, Costo = 100, EstadoEliminado = false };
        _dbContext.EmpresasMantenimiento.Add(empresa);
        _dbContext.Mantenimientos.Add(mantenimiento);
        await _dbContext.SaveChangesAsync();

        var result = await _repository.GetAll();

        result.Should().HaveCount(1);
        result.First().NombreEmpresaMantenimiento.Should().Be("TechFix");
    }

    [Test]
    public async Task Get_ExistingId_ReturnsJoinedData()
    {
        var empresa = new EmpresaMantenimiento { Id = 1, Nombre = "TechFix", EstadoEliminado = false };
        var mantenimiento = new Mantenimiento { Id = 1, IdEmpresa = 1, Costo = 100, EstadoEliminado = false };
        _dbContext.EmpresasMantenimiento.Add(empresa);
        _dbContext.Mantenimientos.Add(mantenimiento);
        await _dbContext.SaveChangesAsync();

        var result = await _repository.Get(1);

        result.Should().NotBeNull();
        result!.NombreEmpresaMantenimiento.Should().Be("TechFix");
    }

    [Test]
    public async Task Get_NonExistingId_ReturnsNotFound()
    {
        var result = await _repository.Get(99);

        result.Should().BeNull();
    }

    [Test]
    public async Task Delete_ValidId_SoftDeletes()
    {
        var mantenimiento = new Mantenimiento { Id = 1, IdEmpresa = 1, Costo = 100, EstadoEliminado = false };
        _dbContext.EmpresasMantenimiento.Add(new EmpresaMantenimiento { Id = 1, Nombre = "TechFix" });
        _dbContext.Mantenimientos.Add(mantenimiento);
        await _dbContext.SaveChangesAsync();

        var result = await _repository.Delete(1);

        result.Should().BeTrue();
        var deleted = await _dbContext.Mantenimientos.IgnoreQueryFilters().FirstOrDefaultAsync(m => m.Id == 1);
        deleted!.EstadoEliminado.Should().BeTrue();
    }
}
