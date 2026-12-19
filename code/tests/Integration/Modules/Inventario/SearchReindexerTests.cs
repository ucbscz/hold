using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using UCB_Hold.Server.Modules.Inventario.Application;
using UCB_Hold.Server.Modules.Inventario.Domain;
using UCB_Hold.Server.Modules.Inventario.Infrastructure;
using UCB_Hold.Server.Shared.Persistence;
using UCB_Hold.Server.Shared.Search;
using UCB_Hold.Tests.Helpers;

namespace UCB_Hold.Tests.Integration.Modules.Inventario;

[TestFixture]
internal class SearchReindexerTests : ServiceTest<SearchReindexer>
{
    private readonly Mock<ISearchIndex<GrupoEquipoDto>> _index = new();

    protected override SearchReindexer CreateService(ApplicationDbContext db) =>
        new(
            InventarioTestHost.Build(db, services => services.AddSingleton(_index.Object))
                .GetRequiredService<IServiceScopeFactory>(),
            NullLogger<SearchReindexer>.Instance
        );

    [SetUp]
    public void ResetIndex() => _index.Reset();

    [Test]
    public async Task StartAsync_IndexesEveryGroup()
    {
        Db.Categorias.Add(new Categoria { Id = 1, Nombre = "Medicion" });
        Db.GruposEquipos.Add(new GrupoEquipo { Id = 1, Nombre = "Sensor", IdCategoria = 1 });
        await Db.SaveChangesAsync();

        await Sut.StartAsync(CancellationToken.None);
        await Sut.StopAsync(CancellationToken.None);

        _index.Verify(index => index.IndexMany(
            It.Is<IReadOnlyCollection<GrupoEquipoDto>>(groups => groups.Count == 1),
            It.IsAny<Func<GrupoEquipoDto, int>>()
        ));
    }

    [Test]
    public async Task StartAsync_SearchEngineDown_IsSkipped()
    {
        _index.Setup(index => index.IndexMany(It.IsAny<IReadOnlyCollection<GrupoEquipoDto>>(), It.IsAny<Func<GrupoEquipoDto, int>>()))
            .ThrowsAsync(new HttpRequestException("down"));

        var action = () => Sut.StartAsync(CancellationToken.None);

        await action.Should().NotThrowAsync();
    }
}
