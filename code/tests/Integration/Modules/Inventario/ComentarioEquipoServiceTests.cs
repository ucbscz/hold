using Ardalis.Result;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using UCB_Hold.Server.Modules.Inventario.Application;
using UCB_Hold.Server.Modules.Inventario.Domain;
using UCB_Hold.Server.Modules.Usuarios.Domain;
using UCB_Hold.Server.Shared.Persistence;
using UCB_Hold.Tests.Helpers;

namespace UCB_Hold.Tests.Integration.Modules.Inventario;

[TestFixture]
internal class ComentarioEquipoServiceTests : ServiceTest<ComentarioEquipoService>
{
    private const int GrupoId = 1;
    private const string Autor = "111";
    private const string Otro = "222";

    protected override ComentarioEquipoService CreateService(ApplicationDbContext db) =>
        InventarioTestHost.Build(db).GetRequiredService<ComentarioEquipoService>();

    [SetUp]
    public async Task Seed()
    {
        Db.Usuarios.AddRange(
            new Usuario { IdCarrera = 1, Carnet = Autor, Email = "ana@ucb.edu.bo", Nombre = "Ana", ApellidoPaterno = "Perez", ApellidoMaterno = "Lopez" },
            new Usuario { IdCarrera = 1, Carnet = Otro, Email = "luis@ucb.edu.bo", Nombre = "Luis", ApellidoPaterno = "Rojas", ApellidoMaterno = "Vaca" }
        );
        Db.Categorias.Add(new Categoria { Id = 1, Nombre = "General" });
        Db.GruposEquipos.Add(new GrupoEquipo { IdCategoria = 1, Id = GrupoId, Nombre = "Sensor", Modelo = "M", Marca = "B" });
        await Db.SaveChangesAsync();
    }

    [TestCase(" ", "Hola", "Usuario requerido")]
    [TestCase(Autor, "   ", "Comentario requerido")]
    public async Task Create_InvalidInput_ReturnsError(string carnet, string contenido, string error)
    {
        var result = await Sut.Create(GrupoId, carnet, new CrearComentarioEquipoDto { Contenido = contenido });

        result.Errors.Should().Contain(error);
    }

    [Test]
    public async Task Create_TooLong_ReturnsError()
    {
        var result = await Sut.Create(GrupoId, Autor, new CrearComentarioEquipoDto { Contenido = new string('x', 1025) });

        result.Errors.Should().Contain("Comentario máximo 1024 caracteres");
    }

    [Test]
    public async Task Create_UnknownGroupOrParent_ReturnsNotFound()
    {
        (await Sut.Create(99, Autor, Comment("Hola"))).Status.Should().Be(ResultStatus.NotFound);
        (await Sut.Create(GrupoId, Autor, Comment("Hola", 99))).Status.Should().Be(ResultStatus.NotFound);
        (await Sut.GetByGrupo(99, null, Autor, false)).Status.Should().Be(ResultStatus.NotFound);
    }

    [Test]
    public async Task Create_TrimsContentAndReturnsAuthorView()
    {
        var result = await Sut.Create(GrupoId, Autor, Comment("  Buen equipo  "));

        result.Status.Should().Be(ResultStatus.Created);
        result.Value.Contenido.Should().Be("Buen equipo");
        result.Value.NombreUsuario.Should().Be("Ana Perez");
        result.Value.PuedeEliminar.Should().BeTrue();
    }

    [Test]
    public async Task GetByGrupo_BuildsThreadsInRequestedOrder()
    {
        var first = await Sut.Create(GrupoId, Autor, Comment("Primero"));
        var second = await Sut.Create(GrupoId, Otro, Comment("Segundo"));
        await Sut.Create(GrupoId, Otro, Comment("Respuesta", first.Value.Id));
        await Sut.ToggleLike(GrupoId, first.Value.Id, Otro, false);

        var recientes = (await Sut.GetByGrupo(GrupoId, null, Autor, false)).Value;
        var antiguos = (await Sut.GetByGrupo(GrupoId, " Antiguos ", Autor, false)).Value;
        var likes = (await Sut.GetByGrupo(GrupoId, "likes", Otro, false)).Value;

        recientes.Select(c => c.Id).Should().Equal(second.Value.Id, first.Value.Id);
        antiguos.Select(c => c.Id).Should().Equal(first.Value.Id, second.Value.Id);
        likes.First().Id.Should().Be(first.Value.Id);
        likes.First().LikedByCurrentUser.Should().BeTrue();
        likes.First().Respuestas.Should().ContainSingle(r => r.Contenido == "Respuesta");
        recientes.Single(c => c.Id == second.Value.Id).PuedeEliminar.Should().BeFalse();
    }

    [Test]
    public async Task ToggleLike_TwiceRemovesTheLike()
    {
        var created = await Sut.Create(GrupoId, Autor, Comment("Hola"));

        var liked = await Sut.ToggleLike(GrupoId, created.Value.Id, Otro, false);
        var unliked = await Sut.ToggleLike(GrupoId, created.Value.Id, Otro.ToUpperInvariant(), false);

        liked.Value.Likes.Should().Be(1);
        liked.Value.LikedByCurrentUser.Should().BeTrue();
        unliked.Value.Likes.Should().Be(0);
    }

    [Test]
    public async Task ToggleLike_WithoutUserOrComment_IsRejected()
    {
        (await Sut.ToggleLike(GrupoId, 1, " ", false)).Status.Should().Be(ResultStatus.Unauthorized);
        (await Sut.ToggleLike(GrupoId, 99, Autor, false)).Status.Should().Be(ResultStatus.NotFound);
    }

    [Test]
    public async Task Delete_RemovesWholeThreadAndAudits()
    {
        var root = await Sut.Create(GrupoId, Autor, Comment("Raiz"));
        var reply = await Sut.Create(GrupoId, Otro, Comment("Respuesta", root.Value.Id));
        await Sut.Create(GrupoId, Autor, Comment("Anidada", reply.Value.Id));
        var other = await Sut.Create(GrupoId, Otro, Comment("Otro hilo"));

        var result = await Sut.Delete(GrupoId, root.Value.Id, Autor, false);

        result.IsSuccess.Should().BeTrue();
        Db.ChangeTracker.Clear();
        (await Db.ComentariosEquipos.Select(c => c.Id).ToListAsync()).Should().Equal(other.Value.Id);
        Db.AuditLogs.Should().Contain(log => log.Detalle == $"Comentario {root.Value.Id} eliminado. Autor: {Autor}");
    }

    [Test]
    public async Task Delete_ChecksUserAndPermissions()
    {
        var created = await Sut.Create(GrupoId, Autor, Comment("Hola"));

        (await Sut.Delete(GrupoId, created.Value.Id, " ", false)).Status.Should().Be(ResultStatus.Unauthorized);
        (await Sut.Delete(GrupoId, 99, Autor, false)).Status.Should().Be(ResultStatus.NotFound);
        (await Sut.Delete(GrupoId, created.Value.Id, Otro, false)).Status.Should().Be(ResultStatus.Forbidden);
        (await Sut.Delete(GrupoId, created.Value.Id, Otro, true)).IsSuccess.Should().BeTrue();
    }

    private static CrearComentarioEquipoDto Comment(string contenido, int? padre = null) =>
        new() { Contenido = contenido, IdComentarioPadre = padre };
}
