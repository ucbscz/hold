using Npgsql;
using UCB_Hold.Server.Shared.Caching;
using UCB_Hold.Server.Shared.Email;
using UCB_Hold.Server.Shared.Persistence.RowLevelSecurity;
using UCB_Hold.Server.Shared.Search;
using UCB_Hold.Server.Shared.Web;

namespace UCB_Hold.Server.Bootstrap;

public static class ServerRegistration
{
    public static WebApplicationBuilder AddServer(this WebApplicationBuilder builder)
    {
        var configuration = builder.Configuration;
        var environment = builder.Environment;
        ServerConfigurationValidator.Validate(configuration);

        builder.Services
            .AddDatabase(configuration)
            .AddWebApi(configuration)
            .AddPlatformSettings(configuration, environment)
            .AddModules(configuration)
            .AddEmailDelivery(configuration)
            .AddDistributedCaching(configuration, environment)
            .AddSearch(configuration)
            .AddCookieSecurity(environment)
            .AddHttpContextAccessor()
            .AddBackgroundJobs(configuration, environment)
            .AddRateLimiter(RequestLimits.Configure)
            .AddProxyForwardedHeaders();
        return builder;
    }

    public static async Task EnsureRowLevelSecurityAsync(this WebApplication app)
    {
        if (!app.Environment.IsDevelopment())
            await RowLevelSecurityGuard.EnsureEnforcedAsync(app.Services.GetRequiredService<NpgsqlDataSource>());
    }
}
