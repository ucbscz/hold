using System.Globalization;
using Ardalis.Result;
using FluentAssertions;
using UCB_Hold.Tests.Helpers;
using UCB_Hold.Server.Modules.Auditoria.Application;
using UCB_Hold.Server.Modules.Auditoria.Domain;
using UCB_Hold.Server.Modules.Auditoria.Infrastructure;
using UCB_Hold.Server.Modules.Inventario.Domain;
using UCB_Hold.Server.Modules.Usuarios.Domain;
using UCB_Hold.Server.Modules.Usuarios.Infrastructure;
using UCB_Hold.Server.Shared.Persistence;
using UCB_Hold.Server.Modules.Inventario.Infrastructure;

namespace UCB_Hold.Tests.Integration.Modules.Auditoria;

[TestFixture]
internal class AuditLogQueryServiceTests : ServiceTest<AuditLogQueryService>
{
    protected override AuditLogQueryService CreateService(ApplicationDbContext db) =>
        new(
            new AuditLogRepository(db),
            new AuditEntityNameResolver(
                [new UsuariosAuditNames(db), new InventarioAuditNames(db, TestBranding.Labels)]
            )
        );

    [Test]
    public async Task GetFiltered_FiltersByActorActionAndDateBeforeLimitingResults()
    {
        var now = DateTime.UtcNow;
        Db.AuditLogs.AddRange(
            BuildLog("Rechazar", "Fernando Terrazas", "12890061", now),
            BuildLog("Aprobar", "Fernando Terrazas", "12890061", now),
            BuildLog("Rechazar", "Otra Persona", "5555555", now)
        );
        await Db.SaveChangesAsync();

        var result = await Sut.GetFiltered(
            true,
            "Prestamo",
            "fernando",
            "Rechazar",
            now.AddMinutes(-1),
            now.AddMinutes(1)
        );

        result.Value.Should().ContainSingle();
        result.Value.Single().AdminCarnet.Should().Be("12890061");
        result.Value.Single().Accion.Should().Be("Rechazar");
    }

    [Test]
    public async Task GetFiltered_ForbidsManagersOutsideLoansAndUsers()
    {
        (await Sut.GetFiltered(false, "Equipo", null, null, null, null))
            .Status.Should().Be(ResultStatus.Forbidden);
        (await Sut.GetFiltered(false, "Prestamo", null, null, null, null))
            .IsSuccess.Should().BeTrue();
    }

    [Test]
    public async Task GetFiltered_SearchMatchesAnyTextColumnIgnoringCase()
    {
        var now = DateTime.UtcNow;
        var withDetail = BuildLog("Editar", "Ana", "100", now);
        withDetail.Detalle = "Cambio de Ubicación";
        Db.AuditLogs.AddRange(withDetail, BuildLog("Editar", "Luis", "200", now));
        await Db.SaveChangesAsync();

        var result = await Sut.GetFiltered(true, null, null, null, null, null, "  UBICACIÓN ");

        result.Value.Should().ContainSingle().Which.AdminNombre.Should().Be("Ana");
    }

    [Test]
    public async Task GetFiltered_SearchByDateReturnsLogsOfThatLocalDay()
    {
        var day = new DateTime(2025, 3, 15, 12, 0, 0, DateTimeKind.Local);
        Db.AuditLogs.AddRange(
            BuildLog("Editar", "Ana", "100", day.ToUniversalTime()),
            BuildLog("Editar", "Luis", "200", day.AddDays(-2).ToUniversalTime())
        );
        await Db.SaveChangesAsync();

        var result = await Sut.GetFiltered(
            true,
            null,
            null,
            null,
            null,
            null,
            day.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)
        );

        result.Value.Should().ContainSingle().Which.AdminNombre.Should().Be("Ana");
    }

    [Test]
    public async Task GetFiltered_ResolvesEquipmentToOperationalCodeAndName()
    {
        Db.Categorias.Add(new Categoria { Id = 1, Nombre = "General" });
        Db.GruposEquipos.Add(new GrupoEquipo { IdCategoria = 1, Id = 4, Nombre = "Osciloscopio", Modelo = "M1", Marca = "Marca" });
        Db.Equipos.Add(new Equipo { Id = 15, IdGrupoEquipo = 4, CodigoImt = 240000015 });
        Db.AuditLogs.Add(BuildEntityLog("Editar", "Equipo", "15"));
        await Db.SaveChangesAsync();

        var result = await Sut.GetFiltered(true, "Equipo", null, null, null, null);

        result.Value.Should().ContainSingle();
        result.Value.Single().EntidadNombre.Should().Be($"{TestBranding.InternalCodeLabel} 240000015 · Osciloscopio");
    }

    [Test]
    public async Task GetFiltered_ResolvesUserWithoutExposingCarnetAsRecordName()
    {
        Db.Usuarios.Add(new Usuario
        {
            IdCarrera = 1,
            Carnet = "12890061",
            Nombre = "Fernando",
            ApellidoPaterno = "Terrazas",
            ApellidoMaterno = "Llanos",
        });
        Db.AuditLogs.Add(BuildEntityLog("Editar", "Usuario", "12890061"));
        await Db.SaveChangesAsync();

        var result = await Sut.GetFiltered(true, "Usuario", null, null, null, null);

        result.Value.Single().EntidadNombre.Should().Be("Fernando Terrazas Llanos");
    }

    [Test]
    public async Task GetFiltered_ResolvesNamesFromSoftDeletedRecords()
    {
        Db.Categorias.Add(new Categoria { Id = 7, Nombre = "Instrumentación", EstadoEliminado = true });
        Db.AuditLogs.Add(BuildEntityLog("Eliminar", "Categoria", "7"));
        await Db.SaveChangesAsync();

        var result = await Sut.GetFiltered(true, "Categoria", null, null, null, null);

        result.Value.Single().EntidadNombre.Should().Be("Instrumentación");
    }

    private static AuditLog BuildEntityLog(string action, string entity, string id) =>
        new()
        {
            Accion = action,
            Entidad = entity,
            EntidadId = id,
            AdminNombre = "Administrador",
            AdminCarnet = "100",
        };

    private static AuditLog BuildLog(
        string action,
        string actorName,
        string actorCarnet,
        DateTime timestamp
    ) =>
        new()
        {
            Accion = action,
            Entidad = "Prestamo",
            EntidadId = "1",
            AdminNombre = actorName,
            AdminCarnet = actorCarnet,
            Timestamp = timestamp,
            EstadoEliminado = false,
        };
}
