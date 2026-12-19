using System.Security.Claims;
using FluentAssertions;
using Hangfire;
using Hangfire.Dashboard;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using UCB_Hold.Server.Shared.Jobs;
using UCB_Hold.Server.Shared.Security;

namespace UCB_Hold.Tests.Unit.Shared;

[TestFixture]
internal class HangfireDashboardAccessPolicyTests
{
    private readonly HangfireDashboardAccessPolicy _policy = new();

    [Test]
    public void Authorize_AuthenticatedAdministrator_IsAllowed() =>
        _policy.Authorize(Context(Identity("test", Permisos.Administrador))).Should().BeTrue();

    [Test]
    public void Authorize_AuthenticatedUserWithoutAdministratorRole_IsDenied() =>
        _policy.Authorize(Context(Identity("test", "estudiante"))).Should().BeFalse();

    [Test]
    public void Authorize_UnauthenticatedIdentityWithAdministratorRole_IsDenied() =>
        _policy.Authorize(Context(Identity(null, Permisos.Administrador))).Should().BeFalse();

    private static ClaimsIdentity Identity(string? authenticationType, string role) =>
        new([new Claim(ClaimTypes.Role, role)], authenticationType);

    private static DashboardContext Context(ClaimsIdentity identity) =>
        new AspNetCoreDashboardContext(
            new Mock<JobStorage>().Object,
            new DashboardOptions(),
            new DefaultHttpContext
            {
                User = new ClaimsPrincipal(identity),
                RequestServices = new ServiceCollection().BuildServiceProvider(),
            }
        );
}
