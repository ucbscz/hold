using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using UCB_Hold.Server.Modules.Inventario.Application;
using UCB_Hold.Server.Modules.Inventario.Domain;
using UCB_Hold.Server.Modules.Inventario.Infrastructure;
using UCB_Hold.Server.Modules.Mantenimientos.Infrastructure;
using UCB_Hold.Server.Shared.Persistence;
using UCB_Hold.Tests.Helpers;

namespace UCB_Hold.Tests.Unit.Modules.Inventario;

[TestFixture]
public class EquipoRepositoryTests
{
    private ApplicationDbContext _dbContext = null!;
    private EquipoRepository _repository = null!;
    private EquipoMapper _mapper = null!;

    [SetUp]
    public async Task SetUp()
    {
        _dbContext = (await TestDatabase.Create()).NewContext();
        await TestCatalog.SeedGrupo(_dbContext);
        _mapper = new EquipoMapper();
        _repository = new EquipoRepository(_dbContext, _mapper, [new MantenimientosDeEquipoEliminado(_dbContext)]);
    }

    [TearDown]
    public void TearDown()
    {
        _dbContext.Dispose();
    }

    [Test]
    public async Task GetMaxCodigoImt_ReturnsMax()
    {
        _dbContext.Equipos.Add(new Equipo { IdGrupoEquipo = TestCatalog.GrupoId, CodigoImt = 10, NumeroSerial = "E1" });
        _dbContext.Equipos.Add(new Equipo { IdGrupoEquipo = TestCatalog.GrupoId, CodigoImt = 20, NumeroSerial = "E2" });
        await _dbContext.SaveChangesAsync();

        var max = await _repository.GetMaxCodigoImt();
        max.Should().Be(20);
    }

    [Test]
    public async Task GetPage_ReturnsBoundedSliceOrderedById()
    {
        var grupo = new GrupoEquipo { IdCategoria = TestCatalog.CategoriaId, Id = 7, Nombre = "G" };
        for (var code = 1; code <= 5; code++)
            _dbContext.Equipos.Add(new Equipo { Id = code, CodigoImt = code, IdGrupoEquipo = 7, GrupoEquipo = grupo, NumeroSerial = $"E{code}" });
        await _dbContext.SaveChangesAsync();

        var page = await _repository.GetPage(2, 2);
        var clamped = await _repository.GetPage(0, 10_000);

        page.Select(e => e.CodigoImt).Should().Equal(3, 4);
        clamped.Should().HaveCount(5);
    }

    [Test]
    public async Task GetMaxCodigoImt_Empty_ReturnsZero()
    {
        var max = await _repository.GetMaxCodigoImt();
        max.Should().Be(0);
    }

    [Test]
    public async Task ExistsByCodigoImt_Exists_ReturnsTrue()
    {
        _dbContext.Equipos.Add(new Equipo { IdGrupoEquipo = TestCatalog.GrupoId, CodigoImt = 10, NumeroSerial = "E1", EstadoEliminado = false });
        await _dbContext.SaveChangesAsync();

        var exists = await _repository.ExistsByCodigoImt(10);
        exists.Should().BeTrue();
    }

    [Test]
    public async Task ExistsByCodigoImt_Deleted_ReturnsFalse()
    {
        _dbContext.Equipos.Add(new Equipo { IdGrupoEquipo = TestCatalog.GrupoId, CodigoImt = 10, NumeroSerial = "E1", EstadoEliminado = true });
        await _dbContext.SaveChangesAsync();

        var exists = await _repository.ExistsByCodigoImt(10);
        exists.Should().BeFalse();
    }

    [Test]
    public async Task FindById_ValidId_ReturnsEntity()
    {
        _dbContext.Equipos.Add(new Equipo { IdGrupoEquipo = TestCatalog.GrupoId, Id = 1, NumeroSerial = "E1", EstadoEliminado = false });
        await _dbContext.SaveChangesAsync();

        var result = await _repository.FindById(1);
        result.Should().NotBeNull();
        result!.Id.Should().Be(1);
    }

    [Test]
    public async Task Delete_ValidId_SoftDeletes()
    {
        _dbContext.Equipos.Add(new Equipo { IdGrupoEquipo = TestCatalog.GrupoId, Id = 1, NumeroSerial = "E1", EstadoEliminado = false });
        await _dbContext.SaveChangesAsync();

        var result = await _repository.Delete(1);
        result.Should().BeTrue();

        var deleted = await _dbContext.Equipos.IgnoreQueryFilters().FirstOrDefaultAsync(e => e.Id == 1);
        deleted!.EstadoEliminado.Should().BeTrue();
    }

    [Test]
    public async Task GetByGrupo_ReturnsMappedList()
    {
        var grupo = new GrupoEquipo { IdCategoria = TestCatalog.CategoriaId, Id = 5, Nombre = "G1" };
        var grupo2 = new GrupoEquipo { IdCategoria = TestCatalog.CategoriaId, Id = 6, Nombre = "G2" };
        _dbContext.GruposEquipos.AddRange(grupo, grupo2);

        _dbContext.Equipos.Add(new Equipo { Id = 1, CodigoImt = 1, IdGrupoEquipo = 5, GrupoEquipo = grupo, NumeroSerial = "E1", EstadoEliminado = false });
        _dbContext.Equipos.Add(new Equipo { Id = 2, CodigoImt = 2, IdGrupoEquipo = 5, GrupoEquipo = grupo, NumeroSerial = "E2", EstadoEliminado = false });
        _dbContext.Equipos.Add(new Equipo { Id = 3, CodigoImt = 3, IdGrupoEquipo = 6, GrupoEquipo = grupo2, NumeroSerial = "E3", EstadoEliminado = false });
        await _dbContext.SaveChangesAsync();

        var list = await _repository.GetByGrupo(5);
        list.Should().HaveCount(2);
        list.Should().Contain(e => e.Id == 1);
        list.Should().Contain(e => e.Id == 2);
    }

    [Test]
    public async Task GetByGavetero_ReturnsMappedList()
    {
        var gavetero = new Gavetero { Id = 10, Nombre = "Gavetero", Mueble = new Mueble { Id = 1, Nombre = "Mueble" } };
        var grupo = new GrupoEquipo { IdCategoria = TestCatalog.CategoriaId, Id = 2, Nombre = "G1" };
        _dbContext.Gaveteros.Add(gavetero);
        _dbContext.GruposEquipos.Add(grupo);

        _dbContext.Equipos.Add(new Equipo { Id = 1, IdGavetero = 10, Gavetero = gavetero, IdGrupoEquipo = 2, GrupoEquipo = grupo, NumeroSerial = "E1", EstadoEliminado = false });
        await _dbContext.SaveChangesAsync();

        var list = await _repository.GetByGavetero(10);
        list.Should().HaveCount(1);
        list.First().Id.Should().Be(1);
    }
}
