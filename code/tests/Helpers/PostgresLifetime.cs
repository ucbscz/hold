namespace UCB_Hold.Tests;

[SetUpFixture]
internal sealed class PostgresLifetime
{
    [OneTimeTearDown]
    public Task Stop() => Helpers.PostgresServer.Stop();
}
