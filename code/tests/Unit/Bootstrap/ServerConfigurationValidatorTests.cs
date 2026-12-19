using FluentAssertions;
using Microsoft.Extensions.Configuration;
using UCB_Hold.Server.Bootstrap;

namespace UCB_Hold.Tests.Unit.Bootstrap;

[TestFixture]
internal class ServerConfigurationValidatorTests
{
    private static Dictionary<string, string?> ValidSettings() =>
        new()
        {
            ["ConnectionStrings:PostgreSQL"] = "Host=localhost;Database=hold;Username=app",
            ["Jwt:Key"] = "test_key_at_least_32_chars_long!!",
            ["Jwt:Issuer"] = "TestIssuer",
            ["Jwt:Audience"] = "TestAudience",
            ["Jwt:ExpiresInMinutes"] = "60",
            ["Jwt:RefreshTokenExpiryDays"] = "30",
        };

    [Test]
    public void Validate_CompleteSettings_DoesNotThrow()
    {
        var action = () => ServerConfigurationValidator.Validate(Build(ValidSettings()));

        action.Should().NotThrow();
    }

    [TestCase("ConnectionStrings:PostgreSQL", "", "ConnectionStrings:PostgreSQL is required.")]
    [TestCase("Jwt:Key", "", "Jwt:Key is required.")]
    [TestCase("Jwt:Key", "short-key", "Jwt:Key must contain at least 32 characters.")]
    [TestCase("Jwt:Issuer", " ", "Jwt:Issuer is required.")]
    [TestCase("Jwt:Audience", "", "Jwt:Audience is required.")]
    [TestCase("Jwt:ExpiresInMinutes", "0", "Jwt:ExpiresInMinutes must be greater than zero.")]
    [TestCase("Jwt:RefreshTokenExpiryDays", "-1", "Jwt:RefreshTokenExpiryDays must be greater than zero.")]
    public void Validate_InvalidSetting_ThrowsWithTheMissingKey(string key, string value, string message)
    {
        var settings = ValidSettings();
        settings[key] = value;

        var action = () => ServerConfigurationValidator.Validate(Build(settings));

        action.Should().Throw<InvalidOperationException>().WithMessage(message);
    }

    [Test]
    public void Validate_WithoutJwtSection_Throws()
    {
        var settings = ValidSettings()
            .Where(setting => !setting.Key.StartsWith("Jwt", StringComparison.Ordinal))
            .ToDictionary(setting => setting.Key, setting => setting.Value);

        var action = () => ServerConfigurationValidator.Validate(Build(settings));

        action.Should().Throw<InvalidOperationException>().WithMessage("Jwt settings are required.");
    }

    private static IConfiguration Build(Dictionary<string, string?> settings) =>
        new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
}
