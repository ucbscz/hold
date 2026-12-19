using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using UCB_Hold.Server.Modules.Inventario.Application;
using UCB_Hold.Server.Shared.Kernel;
using UCB_Hold.Server.Shared.Persistence;
using UCB_Hold.Tests.Helpers;

namespace UCB_Hold.Tests.Integration.Modules.Inventario;

[TestFixture]
internal class CategoriaServiceTests : ServiceTest<ICrudService<CategoriaDto>>
{
    private const string Duplicada = "Ya existe una categoría con ese nombre";

    protected override ICrudService<CategoriaDto> CreateService(ApplicationDbContext db) =>
        InventarioTestHost.Build(db).GetRequiredService<ICrudService<CategoriaDto>>();

    [Test]
    public async Task Create_DuplicateName_ReturnsValidationError()
    {
        await Sut.Create(new CategoriaDto { Nombre = "Medicion" });

        var result = await Sut.Create(new CategoriaDto { Nombre = "Medicion" });

        result.ValidationErrors.Select(error => error.ErrorMessage).Should().Contain(Duplicada);
    }

    [Test]
    public async Task Update_KeepingItsOwnName_Succeeds()
    {
        var created = await Sut.Create(new CategoriaDto { Nombre = "Medicion" });

        var result = await NewSut().Update(created.Value.Id!.Value, new CategoriaDto { Id = created.Value.Id, Nombre = "Medicion" });

        result.IsSuccess.Should().BeTrue();
    }
}
