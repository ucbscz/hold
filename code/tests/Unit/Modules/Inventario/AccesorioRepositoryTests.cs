using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using UCB_Hold.Server.Modules.Inventario.Application;
using UCB_Hold.Server.Modules.Inventario.Domain;
using UCB_Hold.Server.Modules.Inventario.Infrastructure;
using UCB_Hold.Server.Shared.Persistence;
using UCB_Hold.Tests.Helpers;

namespace UCB_Hold.Tests.Unit.Modules.Inventario;

[TestFixture]
public class AccesorioRepositoryTests
{
    private ApplicationDbContext _dbContext = null!;
    private AccesorioRepository _repository = null!;
    private AccesorioMapper _mapper = null!;

    [SetUp]
    public async Task SetUp()
    {
        _dbContext = (await TestDatabase.Create()).NewContext();
        await TestCatalog.SeedEquipo(_dbContext);
        _mapper = new AccesorioMapper();
        _repository = new AccesorioRepository(_dbContext, _mapper);
    }

    [TearDown]
    public void TearDown()
    {
        _dbContext.Dispose();
    }

    [Test]
    public async Task Create_ValidEntity_ReturnsCreated()
    {
        await _dbContext.SaveChangesAsync();

        var entity = new Accesorio { Nombre = "Acc1", IdEquipo = 10, Modelo = "", EstadoEliminado = false };
        await _repository.Add(entity);
        var result = await _repository.Get(entity.Id);

        result.Should().NotBeNull();
        result.Should().NotBeNull();
        result!.Nombre.Should().Be("Acc1");
    }

    [Test]
    public async Task Create_DeletedEntity_PersistsItAsActive()
    {
        var entity = new Accesorio
        {
            Nombre = "Acc1",
            Modelo = "",
            IdEquipo = 10,
            EstadoEliminado = true,
        };

        await _repository.Add(entity);
        var result = await _repository.Get(entity.Id);

        result.Should().NotBeNull();
        var stored = await _dbContext.Accesorios.SingleAsync();
        stored.EstadoEliminado.Should().BeFalse();
    }

    [Test]
    public async Task Update_ValidEntity_ReturnsSuccess()
    {
        var entity = new Accesorio { Nombre = "Acc1", IdEquipo = 10, Modelo = "", EstadoEliminado = false };
        _dbContext.Accesorios.Add(entity);
        await _dbContext.SaveChangesAsync();

        entity.Nombre = "Acc1-Updated";
        var result = await _repository.Update(entity);

        result.Should().BeTrue();
        (await _repository.Get(entity.Id))!.Nombre.Should().Be("Acc1-Updated");
    }

    [Test]
    public async Task Update_NonExistingEntity_ReturnsNotFound()
    {
        var entity = new Accesorio
        {
            IdEquipo = TestCatalog.EquipoId,
            Id = 999,
            Nombre = "Acc1",
            Modelo = "",
            EstadoEliminado = false,
        };

        var result = await _repository.Update(entity);

        result.Should().BeFalse();
        (await _dbContext.Accesorios.IgnoreQueryFilters().CountAsync()).Should().Be(0);
    }

    [Test]
    public async Task Update_SoftDeletedEntity_DoesNotReactivateIt()
    {
        var entity = new Accesorio
        {
            IdEquipo = TestCatalog.EquipoId,
            Nombre = "Acc1",
            Modelo = "",
            EstadoEliminado = true,
        };
        _dbContext.Accesorios.Add(entity);
        await _dbContext.SaveChangesAsync();
        _dbContext.ChangeTracker.Clear();

        entity.Nombre = "Acc1-Updated";
        entity.EstadoEliminado = false;
        var result = await _repository.Update(entity);

        result.Should().BeFalse();
        var stored = await _dbContext.Accesorios.IgnoreQueryFilters().SingleAsync();
        stored.Nombre.Should().Be("Acc1");
        stored.EstadoEliminado.Should().BeTrue();
    }

    [Test]
    public async Task Delete_ExistingId_ReturnsSuccess()
    {
        var entity = new Accesorio { IdEquipo = TestCatalog.EquipoId, Nombre = "Acc1", EstadoEliminado = false };
        _dbContext.Accesorios.Add(entity);
        await _dbContext.SaveChangesAsync();

        var result = await _repository.Delete(entity.Id);

        result.Should().BeTrue();
        var inDb = await _dbContext.Accesorios.FindAsync(entity.Id);
        inDb.Should().NotBeNull();
        inDb!.EstadoEliminado.Should().BeTrue();
    }

    [Test]
    public async Task Delete_NonExistingId_ReturnsNotFound()
    {
        var result = await _repository.Delete(999);

        result.Should().BeFalse();
    }

    [Test]
    public async Task Get_ExistingId_ReturnsDto()
    {
        var entity = new Accesorio { Nombre = "Acc1", IdEquipo = 10, Modelo = "", EstadoEliminado = false };
        _dbContext.Accesorios.Add(entity);
        await _dbContext.SaveChangesAsync();

        var result = await _repository.Get(entity.Id);

        result.Should().NotBeNull();
        result!.Nombre.Should().Be("Acc1");
    }

    [Test]
    public async Task Get_NonExistingId_ReturnsNotFound()
    {
        var result = await _repository.Get(999);

        result.Should().BeNull();
    }

    [Test]
    public async Task GetAll_ReturnsListOfDtos()
    {
        _dbContext.Accesorios.Add(new Accesorio { Nombre = "Acc1", IdEquipo = 10, Modelo = "", EstadoEliminado = false });
        _dbContext.Accesorios.Add(new Accesorio { Nombre = "Acc2", IdEquipo = 10, Modelo = "", EstadoEliminado = false });
        await _dbContext.SaveChangesAsync();

        var result = await _repository.GetAll();

        result.Should().HaveCount(2);
    }
}
