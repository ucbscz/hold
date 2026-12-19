using System.Security.Claims;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using UCB_Hold.Tests.Helpers;
using UCB_Hold.Server.Modules.Auditoria.Application;
using UCB_Hold.Server.Modules.Auditoria.Infrastructure;
using UCB_Hold.Server.Modules.Usuarios.Domain;
using UCB_Hold.Server.Modules.Usuarios.Infrastructure;
using UCB_Hold.Server.Shared.Persistence;

namespace UCB_Hold.Tests.Integration.Modules.Auditoria;

[TestFixture]
internal class AuditLogServiceTests : ServiceTest<AuditLogService>
{
    private const string Carnet = "12890061";

    private RequestContext _request = null!;

    protected override AuditLogService CreateService(ApplicationDbContext db)
    {
        _request = new RequestContext();
        return new(new AuditLogRepository(db), new HttpUsuarioActual(_request), new UsuarioReadRepository(db));
    }

    [Test]
    public async Task Log_StoresTheCurrentActorsFullName()
    {
        await SignIn();

        await Sut.Log(AuditAccion.Editar, "Equipo", "15");

        Db.AuditLogs.Single().AdminNombre.Should().Be("Fernando Terrazas Llanos");
    }

    [Test]
    public async Task Log_WithoutSavingWaitsForTheCallersSave()
    {
        await Sut.Log(AuditAccion.Crear, "Equipo", "15", saveChanges: false);

        Db.AuditLogs.Should().BeEmpty();
        await Db.SaveChangesAsync();
        Db.AuditLogs.Single().AdminCarnet.Should().Be("sistema");
    }

    [Test]
    public async Task LogMany_StoresEveryEntryForTheCurrentActor()
    {
        await SignIn();

        await Sut.LogMany(
            [
                new AuditEntry(AuditAccion.Aprobar, "Prestamo", "1", null),
                new AuditEntry(AuditAccion.Rechazar, "Prestamo", "2", "motivo"),
            ]
        );

        Db.AuditLogs.Should().HaveCount(2).And.OnlyContain(log => log.AdminCarnet == Carnet);
        Db.AuditLogs.Select(log => log.Accion).Should().BeEquivalentTo("Aprobar", "Rechazar");
    }

    [Test]
    public async Task LogMany_IgnoresEmptyBatches()
    {
        await Sut.LogMany([]);

        Db.AuditLogs.Should().BeEmpty();
    }

    [Test]
    public async Task LogAsSystem_IgnoresTheSignedInUser()
    {
        await SignIn();

        await Sut.LogAsSystem(AuditAccion.AtrasadoAutomatico, "Prestamo", "9");

        var log = Db.AuditLogs.Single();
        log.AdminCarnet.Should().Be("sistema");
        log.AdminNombre.Should().Be("Sistema");
        log.Accion.Should().Be("AtrasadoAutomatico");
    }

    private async Task SignIn()
    {
        Db.Usuarios.Add(new Usuario
        {
            IdCarrera = 1,
            Carnet = Carnet,
            Nombre = "Fernando",
            ApellidoPaterno = "Terrazas",
            ApellidoMaterno = "Llanos",
        });
        await Db.SaveChangesAsync();
        _request.HttpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", Carnet)], "test")),
        };
    }

    private sealed class RequestContext : IHttpContextAccessor
    {
        public HttpContext? HttpContext { get; set; }
    }
}
