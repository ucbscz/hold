using Ardalis.Result;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using UCB_Hold.Server.Modules.Inventario.Application;
using UCB_Hold.Server.Modules.Inventario.Domain;
using UCB_Hold.Server.Shared.Persistence;
using UCB_Hold.Server.Shared.Search;
using UCB_Hold.Tests.Helpers;

namespace UCB_Hold.Tests.Integration.Modules.Inventario;

[TestFixture]
internal class GrupoEquipoServiceTests : ServiceTest<IServiceProvider>
{
    private readonly Mock<ISearchIndex<GrupoEquipoDto>> _index = new();

    protected override IServiceProvider CreateService(ApplicationDbContext db) =>
        InventarioTestHost.Build(db, services => services.AddSingleton(_index.Object));

    private GrupoEquipoService Service => Sut.GetRequiredService<GrupoEquipoService>();

    private GrupoEquipoBusqueda Busqueda => Sut.GetRequiredService<GrupoEquipoBusqueda>();

    [SetUp]
    public async Task Seed()
    {
        _index.Reset();
        _index.SetupGet(index => index.Enabled).Returns(true);
        Db.Categorias.AddRange(new Categoria { Id = 1, Nombre = "Medicion" }, new Categoria { Id = 2, Nombre = "Energia" });
        await Db.SaveChangesAsync();
    }

    [Test]
    public async Task Create_ResolvesCategoryByNameAndIndexes()
    {
        var result = await Service.Create(Grupo("Osciloscopio", categoria: "Energia"));

        result.IsSuccess.Should().BeTrue();
        Db.GruposEquipos.Single().IdCategoria.Should().Be(2);
        _index.Verify(index => index.Index(result.Value.Id!.Value, It.IsAny<GrupoEquipoDto>()), Times.Once);
        Db.AuditLogs.Should().Contain(log => log.Entidad == nameof(GrupoEquipo) && log.Accion == "Crear");
    }

    [Test]
    public async Task Create_DuplicateGroup_ReturnsValidationError()
    {
        await Service.Create(Grupo("Osciloscopio"));

        var result = await Service.Create(Grupo("Osciloscopio"));

        result.ValidationErrors.Select(error => error.ErrorMessage)
            .Should().Contain("Ya existe un grupo con ese nombre, modelo y marca");
    }

    [Test]
    public async Task Create_UnknownCategoryOrCareer_ReturnsValidationErrors()
    {
        var unknownCategory = Grupo("Fuente");
        unknownCategory.IdCategoria = 99;
        unknownCategory.IdCarrera = 99;
        var unresolvedCategory = Grupo("Fuente");
        unresolvedCategory.IdCategoria = 0;

        var unknown = await Service.Create(unknownCategory);
        var unresolved = await Service.Create(unresolvedCategory);

        unknown.ValidationErrors.Select(error => error.ErrorMessage)
            .Should().Contain(["Categoría no existe", "La carrera no existe"]);
        unresolved.ValidationErrors.Select(error => error.ErrorMessage).Should().Contain("IdCategoria requerido");
    }

    [Test]
    public async Task Update_ReindexesAndAudits()
    {
        var created = await Service.Create(Grupo("Osciloscopio"));
        var dto = Grupo("Osciloscopio digital");

        var result = await Service.Update(created.Value.Id!.Value, dto);

        result.IsSuccess.Should().BeTrue();
        result.Value.Nombre.Should().Be("Osciloscopio digital");
        _index.Verify(index => index.Index(created.Value.Id!.Value, It.IsAny<GrupoEquipoDto>()), Times.Exactly(2));
        Db.AuditLogs.Should().Contain(log => log.Accion == "Editar" && log.Detalle != null);
    }

    [Test]
    public async Task CreateAndUpdate_DoNotOverwriteStockDerivedFromEquipment()
    {
        var dto = Grupo("Osciloscopio");
        dto.Cantidad = 50;
        dto.CostoPromedio = 900m;
        var created = await Service.Create(dto);
        var grupo = Db.GruposEquipos.Single();
        grupo.Cantidad.Should().Be(0);
        grupo.ActualizarExistencias(2, 300);
        await Db.SaveChangesAsync();

        await Service.Update(created.Value.Id!.Value, dto);

        Db.ChangeTracker.Clear();
        var stored = Db.GruposEquipos.Single();
        stored.Cantidad.Should().Be(2);
        stored.CostoPromedio.Should().Be(150m);
    }

    [Test]
    public async Task Delete_RemovesFromIndex()
    {
        var created = await Service.Create(Grupo("Osciloscopio"));

        var result = await Service.Delete(created.Value.Id!.Value);

        result.IsSuccess.Should().BeTrue();
        _index.Verify(index => index.Remove(created.Value.Id!.Value), Times.Once);
    }

    [TestCase(0, 1)]
    [TestCase(1, 0)]
    [TestCase(1, 10001)]
    public async Task GetComponents_InvalidPage_ReturnsError(int id, int page)
    {
        var result = await Service.GetComponents(id, page, CancellationToken.None);

        result.Errors.Should().Contain("Página o grupo no válido");
    }

    [Test]
    public async Task GetComponents_ValidPage_ReturnsComponents()
    {
        var result = await Service.GetComponents(1, 1, CancellationToken.None);

        result.Status.Should().Be(ResultStatus.Ok);
    }

    [Test]
    public async Task Search_WithIndex_ReturnsGroupsInIndexOrderFilteredByCategory()
    {
        var first = await Service.Create(Grupo("Osciloscopio"));
        var second = await Service.Create(Grupo("Osciloscopio portatil", categoria: "Energia"));
        _index.Setup(index => index.Search(It.IsAny<SearchQuery>()))
            .ReturnsAsync(Result<IReadOnlyCollection<int>>.Success([second.Value.Id!.Value, first.Value.Id!.Value, 99]));

        var all = await Busqueda.Search("osci");
        var filtered = await Busqueda.Search("osci", "Energia");

        all.Value.Select(g => g.Id).Should().Equal(second.Value.Id, first.Value.Id);
        filtered.Value.Should().ContainSingle(g => g.Id == second.Value.Id);
    }

    [Test]
    public async Task Search_IndexFailsOrEmpty_FallsBackToCachedDatabaseSearch()
    {
        await Service.Create(Grupo("Osciloscopio"));
        _index.Setup(index => index.Search(It.IsAny<SearchQuery>()))
            .ReturnsAsync(Result<IReadOnlyCollection<int>>.Error("caido"));

        var fromDatabase = await Busqueda.Search("Osci");
        Db.GruposEquipos.RemoveRange(Db.GruposEquipos);
        await Db.SaveChangesAsync();
        var fromCache = await Busqueda.Search("Osci");
        _index.Setup(index => index.Search(It.IsAny<SearchQuery>()))
            .ReturnsAsync(Result<IReadOnlyCollection<int>>.Success([]));
        var empty = await Busqueda.Search("Osci");

        fromDatabase.Value.Should().ContainSingle();
        fromCache.Value.Should().ContainSingle();
        empty.Value.Should().BeEmpty();
    }

    [Test]
    public async Task Search_WithoutName_UsesDatabaseByCategory()
    {
        await Service.Create(Grupo("Osciloscopio", categoria: "Energia"));
        await Service.Create(Grupo("Multimetro"));

        var result = await Busqueda.Search(null, "Energia");

        result.Value.Should().ContainSingle(g => g.Nombre == "Osciloscopio");
    }

    private static GrupoEquipoDto Grupo(string nombre, string? categoria = null) =>
        new()
        {
            Nombre = nombre,
            Modelo = "M1",
            Marca = "Rigol",
            Descripcion = "Equipo",
            UrlImagen = "https://cdn.example.com/x.png",
            IdCategoria = categoria == null ? 1 : null,
            NombreCategoria = categoria,
        };
}
