using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using UCB_Hold.Server.Modules.Inventario.Application;
using UCB_Hold.Server.Modules.Inventario.Domain;
using UCB_Hold.Server.Modules.Inventario.Infrastructure;
using UCB_Hold.Server.Shared.Persistence;
using UCB_Hold.Tests.Helpers;

namespace UCB_Hold.Tests.Unit.Modules.Inventario;

[TestFixture]
public class ComponenteRepositoryTests
{
    private ApplicationDbContext _dbContext = null!;
    private ComponenteRepository _repository = null!;
    private ComponenteMapper _mapper = null!;

    [SetUp]
    public async Task SetUp()
    {
        _dbContext = (await TestDatabase.Create()).NewContext();
        await TestCatalog.SeedEquipo(_dbContext);
        _mapper = new ComponenteMapper();
        _repository = new ComponenteRepository(_dbContext, _mapper);
    }

    [TearDown]
    public void TearDown()
    {
        _dbContext.Dispose();
    }

    [Test]
    public async Task Get_ExistingId_ReturnsDto()
    {
        var entity = new Componente { IdEquipo = TestCatalog.EquipoId, Id = 1, EstadoEliminado = false };
        _dbContext.Componentes.Add(entity);
        await _dbContext.SaveChangesAsync();

        var result = await _repository.Get(1);

        result.Should().NotBeNull();
    }

    [Test]
    public async Task GetAll_ReturnsList()
    {
        _dbContext.Componentes.Add(new Componente { IdEquipo = TestCatalog.EquipoId, Id = 1, EstadoEliminado = false });
        _dbContext.Componentes.Add(new Componente { IdEquipo = TestCatalog.EquipoId, Id = 2, EstadoEliminado = false });
        await _dbContext.SaveChangesAsync();

        var result = await _repository.GetAll();

        result.Should().HaveCount(2);
    }

    [Test]
    public async Task Create_ValidEntity_ReturnsCreated()
    {
        var entity = new Componente { IdEquipo = TestCatalog.EquipoId, Id = 1, EstadoEliminado = false };
        await _repository.Add(entity);
        var result = await _repository.Get(entity.Id);

        result.Should().NotBeNull();
    }

    [Test]
    public async Task Delete_ExistingId_ReturnsSuccess()
    {
        var entity = new Componente { IdEquipo = TestCatalog.EquipoId, Id = 1, EstadoEliminado = false };
        _dbContext.Componentes.Add(entity);
        await _dbContext.SaveChangesAsync();

        var result = await _repository.Delete(1);
        result.Should().BeTrue();
    }
}
