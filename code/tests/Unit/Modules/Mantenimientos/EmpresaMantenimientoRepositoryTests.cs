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
public class EmpresaMantenimientoRepositoryTests
{
    private ApplicationDbContext _dbContext = null!;
    private EmpresaMantenimientoRepository _repository = null!;
    private EmpresaMantenimientoMapper _mapper = null!;

    [SetUp]
    public async Task SetUp()
    {
        _dbContext = (await TestDatabase.Create()).NewContext();
        _mapper = new EmpresaMantenimientoMapper();
        var mantenimientoMapper = new MantenimientoMapper();
        var mantenimientoRepository = new MantenimientoRepository(_dbContext, mantenimientoMapper, new EquipoConsultas(_dbContext), TestBranding.Clock);
        _repository = new EmpresaMantenimientoRepository(_dbContext, _mapper, mantenimientoRepository);
    }

    [TearDown]
    public void TearDown()
    {
        _dbContext.Dispose();
    }

    [Test]
    public async Task Get_ExistingId_ReturnsDto()
    {
        var entity = new EmpresaMantenimiento { Id = 1, Nombre = "Empresa 1", EstadoEliminado = false };
        _dbContext.EmpresasMantenimiento.Add(entity);
        await _dbContext.SaveChangesAsync();

        var result = await _repository.Get(1);

        result.Should().NotBeNull();
    }

    [Test]
    public async Task GetAll_ReturnsList()
    {
        _dbContext.EmpresasMantenimiento.Add(new EmpresaMantenimiento { Id = 1, Nombre = "Empresa 1", EstadoEliminado = false });
        _dbContext.EmpresasMantenimiento.Add(new EmpresaMantenimiento { Id = 2, Nombre = "Empresa 2", EstadoEliminado = false });
        await _dbContext.SaveChangesAsync();

        var result = await _repository.GetAll();

        result.Should().HaveCount(2);
    }

    [Test]
    public async Task Create_ValidEntity_ReturnsCreated()
    {
        var entity = new EmpresaMantenimiento { Id = 1, Nombre = "Empresa 1", EstadoEliminado = false };
        await _repository.Add(entity);
        var result = await _repository.Get(entity.Id);

        result.Should().NotBeNull();
    }

    [Test]
    public async Task Delete_ExistingId_ReturnsSuccess()
    {
        var entity = new EmpresaMantenimiento { Id = 1, Nombre = "Empresa 1", EstadoEliminado = false };
        _dbContext.EmpresasMantenimiento.Add(entity);
        await _dbContext.SaveChangesAsync();

        var result = await _repository.Delete(1);
        result.Should().BeTrue();
    }
}
