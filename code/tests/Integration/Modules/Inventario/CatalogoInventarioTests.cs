using Ardalis.Result;
using FluentAssertions;
using UCB_Hold.Tests.Helpers;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using UCB_Hold.Server.Modules.Auditoria;
using UCB_Hold.Server.Modules.Inventario;
using UCB_Hold.Server.Modules.Auditoria.Application;
using UCB_Hold.Server.Modules.Auditoria.Infrastructure;
using UCB_Hold.Server.Modules.Inventario.Application;
using UCB_Hold.Server.Modules.Inventario.Domain;
using UCB_Hold.Server.Modules.Inventario.Infrastructure;
using UCB_Hold.Server.Modules.Prestamos.Domain;
using UCB_Hold.Server.Modules.Prestamos.Infrastructure;
using UCB_Hold.Server.Modules.Usuarios.Application;
using UCB_Hold.Server.Modules.Usuarios.Domain;
using UCB_Hold.Server.Modules.Usuarios.Infrastructure;
using UCB_Hold.Server.Shared.Kernel;
using UCB_Hold.Server.Shared.Persistence;

namespace UCB_Hold.Tests.Integration.Modules.Inventario;

[TestFixture]
internal class CatalogoInventarioTests : ServiceTest<ICrudService<CatalogoInventarioDto>>
{
    protected override ICrudService<CatalogoInventarioDto> CreateService(ApplicationDbContext db) =>
        Catalog(db, CatalogosInventario.Ambientes);

    [Test]
    public async Task Create_TrimsAndRejectsDuplicateName()
    {
        (await Sut.Create(new CatalogoInventarioDto { Nombre = " Laboratorio " })).IsSuccess.Should().BeTrue();
        (await Sut.Create(new CatalogoInventarioDto { Nombre = "Laboratorio" })).Status.Should().Be(ResultStatus.Conflict);
        Db.ChangeTracker.Clear();
        Db.Ambientes.Single().Nombre.Should().Be("Laboratorio");
    }

    [Test]
    public async Task Delete_RejectsCatalogAssignedToEquipment()
    {
        var result = await Sut.Create(new CatalogoInventarioDto { Nombre = "Sala principal" });
        Db.Categorias.Add(new Categoria { Id = 1, Nombre = "General" });
        Db.GruposEquipos.Add(new GrupoEquipo { Id = 1, Nombre = "Sensor", IdCategoria = 1 });
        Db.Equipos.Add(new Equipo { Id = 1, IdGrupoEquipo = 1, IdAmbiente = result.Value.Id, CodigoImt = 1 });
        await Db.SaveChangesAsync();
        (await Sut.Delete(result.Value.Id!.Value)).Status.Should().Be(ResultStatus.Conflict);
    }

    [Test]
    public async Task Delete_UnassignedProcedencia_Succeeds()
    {
        var procedencias = Catalog(Db, CatalogosInventario.Procedencias);
        var result = await procedencias.Create(new CatalogoInventarioDto { Nombre = "Donación" });

        (await procedencias.Delete(result.Value.Id!.Value)).IsSuccess.Should().BeTrue();
    }

    [Test]
    public async Task Services_ResolveAndListBothCatalogs()
    {
        (await Sut.GetAll()).IsSuccess.Should().BeTrue();
        (await Catalog(Db, CatalogosInventario.Procedencias).GetAll()).IsSuccess.Should().BeTrue();
    }

    [TestCase(TipoUsuario.Estudiante, false)]
    [TestCase(TipoUsuario.Administrador, false)]
    [TestCase(TipoUsuario.Administrador_Laboratorio, true)]
    public async Task Create_RejectsInvalidResponsible(TipoUsuario rol, bool bloqueado)
    {
        Db.Usuarios.Add(new Usuario { IdCarrera = 1, Carnet = "123", Rol = rol, Bloqueado = bloqueado });
        await Db.SaveChangesAsync();
        (await Sut.Create(new CatalogoInventarioDto { Nombre = "Sala", CarnetAdministrador = "123" }))
            .Status.Should().Be(ResultStatus.Invalid);
    }

    [Test]
    public async Task GetAll_ProjectsResponsibleFullName()
    {
        Db.Usuarios.Add(new Usuario { IdCarrera = 1, Carnet = "123", Nombre = "Fernando", ApellidoPaterno = "Terrazas", ApellidoMaterno = "Llanos", Rol = TipoUsuario.Administrador_Laboratorio });
        await Db.SaveChangesAsync();
        (await Sut.Create(new CatalogoInventarioDto { Nombre = "Sala", CarnetAdministrador = "123" })).IsSuccess.Should().BeTrue();
        var result = await Sut.GetAll();
        result.Value.Single().NombreAdministrador.Should().Be("Fernando Terrazas Llanos");
    }

    [Test]
    public async Task Update_PersistsEditedName()
    {
        var created = await Sut.Create(new CatalogoInventarioDto { Nombre = "Sala inicial" });

        var updated = await Sut.Update(created.Value.Id!.Value, new CatalogoInventarioDto { Nombre = "Sala actualizada" });

        updated.IsSuccess.Should().BeTrue();
        Db.ChangeTracker.Clear();
        Db.Ambientes.Single(ambiente => ambiente.Id == created.Value.Id)
            .Nombre.Should().Be("Sala actualizada");
    }

    [Test]
    public async Task Delete_RejectsCatalogAssignedToFurniture()
    {
        var result = await Sut.Create(new CatalogoInventarioDto { Nombre = "Sala" });
        Db.Muebles.Add(new Mueble { IdAmbiente = result.Value.Id, Nombre = "Armario" });
        await Db.SaveChangesAsync();
        (await Sut.Delete(result.Value.Id!.Value)).Status.Should().Be(ResultStatus.Conflict);
    }

    [Test]
    public async Task LoanLocation_UsesFurnitureEnvironmentBeforeLegacyEquipmentEnvironment()
    {
        Db.Usuarios.Add(new Usuario { IdCarrera = 1, Carnet = "123", Nombre = "Ana", ApellidoPaterno = "Perez", ApellidoMaterno = "Lopez", Rol = TipoUsuario.Administrador_Laboratorio });
        Db.Ambientes.AddRange(new Ambiente { Id = 1, Nombre = "Laboratorio", CarnetAdministrador = "123" }, new Ambiente { Id = 2, Nombre = "Antiguo" });
        Db.Muebles.Add(new Mueble { Id = 1, Nombre = "Mueble A", IdAmbiente = 1, Ubicacion = "Entrada" });
        Db.Gaveteros.Add(new Gavetero { Id = 1, Nombre = "Gavetero 2", IdMueble = 1 });
        Db.Categorias.Add(new Categoria { Id = 1, Nombre = "General" });
        Db.GruposEquipos.Add(new GrupoEquipo { IdCategoria = 1, Id = 1, Nombre = "Sensor" });
        Db.Equipos.Add(new Equipo { Id = 1, CodigoImt = 123, IdGavetero = 1, IdAmbiente = 2, IdGrupoEquipo = 1 });
        Db.Prestamos.Add(new Prestamo { Id = 1, Carnet = "123" });
        Db.DetallesPrestamos.Add(new DetallePrestamo { IdPrestamo = 1, IdEquipo = 1, IdGrupoEquipo = 1 });
        await Db.SaveChangesAsync();
        var result = await new PrestamoReadRepository(Db).Get(1);
        result.Should().NotBeNull();
        result!.UbicacionEquipo.Should().Be("Laboratorio");
        result!.NombreMueble.Should().Be("Mueble A");
        result!.NombreGavetero.Should().Be("Gavetero 2");
        result!.AdministradorAmbiente.Should().Be("Ana Perez Lopez");
        var equipment = await new EquipoRepository(Db, new EquipoMapper(), []).Get(1);
        equipment.Should().NotBeNull();
        equipment!.Ubicacion.Should().Be("Laboratorio");
        var furniture = await new Repository<Mueble, MuebleDto>(Db, new MuebleMapper()).Get(1);
        furniture.Should().NotBeNull();
        furniture!.NombreAmbiente.Should().Be("Laboratorio");
    }

    private static ICrudService<CatalogoInventarioDto> Catalog(ApplicationDbContext db, string key)
    {
        var services = new ServiceCollection();
        services.AddSingleton(db);
        services.AddSingleton<IHttpContextAccessor, HttpContextAccessor>();
        services.AddScoped<UsuarioReadRepository>();
        services.AddScoped<IAuditActorDirectory>(sp => sp.GetRequiredService<UsuarioReadRepository>());
        services.AddScoped<IUsuarioConsultas>(sp => sp.GetRequiredService<UsuarioReadRepository>());
        services.AddAuditoriaModule();
        services.AddInventoryCatalogs();
        var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
        return provider.CreateScope().ServiceProvider.GetRequiredKeyedService<ICrudService<CatalogoInventarioDto>>(key);
    }
}
