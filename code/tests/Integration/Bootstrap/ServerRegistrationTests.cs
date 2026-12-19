using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using UCB_Hold.Server.Bootstrap;
using UCB_Hold.Server.Shared.Configuration;

namespace UCB_Hold.Tests.Integration.Bootstrap;

[TestFixture]
internal class ServerRegistrationTests
{
    private static readonly Dictionary<string, string?> Settings = new()
    {
        ["ConnectionStrings:PostgreSQL"] = "Host=localhost;Database=hold;Username=app",
        ["Jwt:Key"] = "test_key_at_least_32_chars_long!!",
        ["Jwt:Issuer"] = "TestIssuer",
        ["Jwt:Audience"] = "TestAudience",
        ["Branding:ProductName"] = "Plataforma",
        ["Branding:InternalCodeLabel"] = "IMT",
        ["Branding:OrganizationCodeLabel"] = "UCB",
        ["Region:Name"] = "Bolivia",
        ["Region:TimeZoneId"] = "America/La_Paz",
        ["DataProtection:ApplicationName"] = "Plataforma",
        ["DataProtection:PayloadMarker"] = "PLT1",
        ["DataProtection:TextMarker"] = "plataforma:v1:",
        ["Authentication:InstitutionalDomain"] = "ucb.edu.bo",
        ["Email:Enabled"] = "false",
        ["Hangfire:Enabled"] = "false",
    };

    [Test]
    public async Task AddServer_ResolvesEveryControllerAndBuildsThePipeline()
    {
        await using var app = BuildApp(Environments.Development);
        app.UseServerPipeline();
        using var scope = app.Services.CreateScope();

        var controllers = typeof(ServerRegistration).Assembly.GetTypes()
            .Where(type => type is { IsAbstract: false } && type.IsSubclassOf(typeof(ControllerBase)))
            .ToList();

        controllers.Should().NotBeEmpty();
        foreach (var controller in controllers)
            ActivatorUtilities.CreateInstance(scope.ServiceProvider, controller).Should().NotBeNull();
        app.Services.GetRequiredService<RegionClock>().Name.Should().Be("Bolivia");
        app.Services.GetRequiredService<IDistributedCache>().Should().BeOfType<MemoryDistributedCache>();
    }

    [Test]
    public async Task UseServerPipeline_OutsideDevelopment_BuildsWithHttpsRedirection()
    {
        await using var app = BuildApp(Environments.Staging);

        var action = () => app.UseServerPipeline();

        action.Should().NotThrow();
    }

    [Test]
    public void AddServer_WithoutRegion_Throws()
    {
        var settings = new Dictionary<string, string?>(Settings) { ["Region:TimeZoneId"] = "" };

        var action = () => CreateBuilder(Environments.Development, settings).AddServer();

        action.Should().Throw<InvalidOperationException>().WithMessage("Region:Name and TimeZoneId are required.");
    }

    private static WebApplication BuildApp(string environment) =>
        CreateBuilder(environment, Settings).AddServer().Build();

    private static WebApplicationBuilder CreateBuilder(
        string environment,
        Dictionary<string, string?> settings
    )
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            EnvironmentName = environment,
            ApplicationName = typeof(ServerRegistration).Assembly.GetName().Name,
        });
        builder.Configuration.AddInMemoryCollection(settings);
        return builder;
    }
}
