using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using UCB_Hold.Server.Modules.Mantenimientos.Application;
using UCB_Hold.Server.Modules.Mantenimientos.Domain;
using UCB_Hold.Server.Modules.Mantenimientos.Infrastructure;
using UCB_Hold.Server.Shared.Persistence;
using UCB_Hold.Server.Modules.Inventario.Infrastructure;

namespace UCB_Hold.Tests.Unit.Modules.Mantenimientos;

[TestFixture]
public class MantenimientoRepositoryTests
{
    private ApplicationDbContext _dbContext = null!;
    private MantenimientoRepository _repository = null!;
    private MantenimientoMapper _mapper = null!;

    [SetUp]
    public void SetUp()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _dbContext = new ApplicationDbContext(options);
        _mapper = new MantenimientoMapper();
        _repository = new MantenimientoRepository(_dbContext, _mapper, new EquipoConsultas(_dbContext));
    }

    [TearDown]
    public void TearDown()
    {
        _dbContext.Dispose();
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

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().HaveCount(1);
        result.Value.First().NombreEmpresaMantenimiento.Should().Be("TechFix");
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

        result.IsSuccess.Should().BeTrue();
        result.Value.NombreEmpresaMantenimiento.Should().Be("TechFix");
    }

    [Test]
    public async Task Get_NonExistingId_ReturnsNotFound()
    {
        var result = await _repository.Get(99);

        result.IsSuccess.Should().BeFalse();
    }

    [Test]
    public async Task Delete_ValidId_SoftDeletes()
    {
        var mantenimiento = new Mantenimiento { Id = 1, Costo = 100, EstadoEliminado = false };
        _dbContext.Mantenimientos.Add(mantenimiento);
        await _dbContext.SaveChangesAsync();

        var result = await _repository.Delete(1);

        result.IsSuccess.Should().BeTrue();
        var deleted = await _dbContext.Mantenimientos.IgnoreQueryFilters().FirstOrDefaultAsync(m => m.Id == 1);
        deleted!.EstadoEliminado.Should().BeTrue();
    }
}
