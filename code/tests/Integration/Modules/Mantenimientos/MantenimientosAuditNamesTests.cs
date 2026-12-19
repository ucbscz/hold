using FluentAssertions;
using UCB_Hold.Server.Modules.Mantenimientos.Domain;
using UCB_Hold.Server.Modules.Mantenimientos.Infrastructure;
using UCB_Hold.Server.Shared.Persistence;
using UCB_Hold.Tests.Helpers;

namespace UCB_Hold.Tests.Integration.Modules.Mantenimientos;

[TestFixture]
internal class MantenimientosAuditNamesTests : ServiceTest<MantenimientosAuditNames>
{
    protected override MantenimientosAuditNames CreateService(ApplicationDbContext db) => new(db);

    [SetUp]
    public async Task Seed()
    {
        Db.EmpresasMantenimiento.Add(new EmpresaMantenimiento { Id = 1, Nombre = "TechFix", EstadoEliminado = true });
        Db.Mantenimientos.Add(new Mantenimiento { Id = 7, IdEmpresa = 1 });
        await Db.SaveChangesAsync();
    }

    [Test]
    public async Task FindNames_KnownEntities_IncludeDeletedRecords()
    {
        (await Sut.FindNames(nameof(EmpresaMantenimiento), ["1", "x"]))
            .Should().Equal(new Dictionary<string, string> { ["1"] = "TechFix" });
        (await Sut.FindNames(nameof(Mantenimiento), ["7"]))
            .Should().Equal(new Dictionary<string, string> { ["7"] = "Mantenimiento con TechFix" });
    }

    [Test]
    public async Task FindNames_OtherEntity_ReturnsNull() =>
        (await Sut.FindNames("Equipo", ["1"])).Should().BeNull();
}
