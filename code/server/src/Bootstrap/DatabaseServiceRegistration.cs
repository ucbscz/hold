using Microsoft.EntityFrameworkCore;
using UCB_Hold.Server.Shared.Configuration;
using UCB_Hold.Server.Shared.Persistence;
using UCB_Hold.Server.Shared.Persistence.RowLevelSecurity;

namespace UCB_Hold.Server.Bootstrap;

public static class DatabaseServiceRegistration
{
    public static IServiceCollection AddDatabase(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        var dataSource = PostgresDataSource.Create(configuration.GetConnectionString(ConfigurationKeys.PostgreSql));

        services.AddSingleton(dataSource);
        services.AddDbContext<ApplicationDbContext>(
            (provider, options) =>
                options
                    .UseNpgsql(dataSource)
                    .AddInterceptors(
                        new RowLevelSecurityInterceptor(
                            provider.GetRequiredService<IHttpContextAccessor>()
                        )
                    )
        );
        return services;
    }
}
