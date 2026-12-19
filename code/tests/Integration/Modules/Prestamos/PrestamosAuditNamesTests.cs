using FluentAssertions;
using UCB_Hold.Server.Modules.Prestamos.Domain;
using UCB_Hold.Server.Modules.Prestamos.Infrastructure;
using UCB_Hold.Server.Shared.Persistence;
using UCB_Hold.Tests.Helpers;
using static UCB_Hold.Tests.Helpers.PrestamosTestData;

namespace UCB_Hold.Tests.Integration.Modules.Prestamos;

[TestFixture]
internal class PrestamosAuditNamesTests : ServiceTest<PrestamosAuditNames>
{
    protected override PrestamosAuditNames CreateService(ApplicationDbContext db) => new(db);

    [Test]
    public async Task FindNames_Loans_UseTheBorrowerNameIncludingDeletedLoans()
    {
        await SeedCatalog(Db);
        var withUser = await SeedLoan(Db, EstadoPrestamo.Pendiente, LunesNueveAm, LunesNueveAm.AddHours(2));
        Db.Prestamos.Add(new Prestamo { Id = 50, Carnet = OtroCarnet, EstadoEliminado = true });
        await Db.SaveChangesAsync();

        (await Sut.FindNames(nameof(Prestamo), [withUser.Id.ToString(), "50", "x"]))
            .Should().Equal(new Dictionary<string, string>
            {
                [withUser.Id.ToString()] = "Préstamo de Test User",
                ["50"] = "Préstamo de Otro User",
            });
    }

    [Test]
    public async Task FindNames_OtherEntity_ReturnsNull() =>
        (await Sut.FindNames("Equipo", ["1"])).Should().BeNull();
}
