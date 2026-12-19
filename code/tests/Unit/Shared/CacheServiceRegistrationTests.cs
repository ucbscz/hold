using FluentAssertions;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.StackExchangeRedis;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using UCB_Hold.Server.Shared.Caching;

namespace UCB_Hold.Tests.Unit.Shared;

[TestFixture]
internal class CacheServiceRegistrationTests
{
    [Test]
    public void AddDistributedCaching_EnabledRedisWithConnection_UsesRedis()
    {
        using var provider = Register(
            Environments.Production,
            new()
            {
                ["Redis:ConnectionString"] = "localhost:6379",
                ["Redis:InstanceName"] = "Plataforma:",
                ["Redis:ConnectTimeoutMilliseconds"] = "1500",
            }
        );

        provider.GetRequiredService<IDistributedCache>().Should().BeAssignableTo<RedisCache>();
        var options = provider.GetRequiredService<IOptions<RedisCacheOptions>>().Value;
        options.InstanceName.Should().Be("Plataforma:");
        options.ConfigurationOptions!.ConnectTimeout.Should().Be(1500);
        options.ConfigurationOptions.AbortOnConnectFail.Should().BeFalse();
        provider.GetRequiredService<CacheRepository>().Should().NotBeNull();
    }

    [TestCase("Development", null, "localhost:6379")]
    [TestCase("Production", "false", "localhost:6379")]
    [TestCase("Production", "true", "")]
    public void AddDistributedCaching_WithoutUsableRedis_UsesMemory(
        string environment,
        string? enabled,
        string connection
    )
    {
        using var provider = Register(
            environment,
            new() { ["Redis:Enabled"] = enabled, ["Redis:ConnectionString"] = connection }
        );

        provider.GetRequiredService<IDistributedCache>().Should().BeOfType<MemoryDistributedCache>();
    }

    private static ServiceProvider Register(string environmentName, Dictionary<string, string?> settings)
    {
        var environment = new Mock<IHostEnvironment>();
        environment.SetupGet(item => item.EnvironmentName).Returns(environmentName);
        var services = new ServiceCollection();
        services.AddSingleton<ILoggerFactory>(NullLoggerFactory.Instance);
        services.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));

        services.AddDistributedCaching(
            new ConfigurationBuilder().AddInMemoryCollection(settings).Build(),
            environment.Object
        );

        return services.BuildServiceProvider();
    }
}
