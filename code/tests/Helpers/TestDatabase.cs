using Microsoft.EntityFrameworkCore;
using Npgsql;
using UCB_Hold.Server.Shared.Persistence;

namespace UCB_Hold.Tests.Helpers;

internal sealed class TestDatabase
{
    private readonly NpgsqlDataSource _dataSource;

    private TestDatabase(NpgsqlDataSource dataSource) => _dataSource = dataSource;

    public static async Task<TestDatabase> Create()
    {
        await PostgresServer.Reset();
        return new TestDatabase(await PostgresServer.DataSource());
    }

    public ApplicationDbContext NewContext() =>
        new(new DbContextOptionsBuilder<ApplicationDbContext>().UseNpgsql(_dataSource).Options);
}
