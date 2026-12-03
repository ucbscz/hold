using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using UCB_Hold.Server.Bootstrap;
using UCB_Hold.Server.Modules.Prestamos.Domain;
using UCB_Hold.Server.Shared.Persistence;

namespace UCB_Hold.Tests.Unit.Shared;

[TestFixture]
internal class DatabaseServiceRegistrationTests
{
    [Test]
    public void AddDatabase_TranslatesEnumQueries()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["ConnectionStrings:PostgreSQL"] = "Host=localhost;Database=hold;Username=app",
                }
            )
            .Build();
        using var provider = new ServiceCollection()
            .AddHttpContextAccessor()
            .AddDatabase(configuration)
            .BuildServiceProvider();
        using var scope = provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var sql = db.Set<Prestamo>()
            .Where(prestamo => prestamo.EstadoPrestamo == EstadoPrestamo.Activo)
            .ToQueryString();

        sql.Should().Contain("'activo'");
    }
}
