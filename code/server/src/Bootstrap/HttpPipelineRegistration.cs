using Microsoft.AspNetCore.CookiePolicy;
using Microsoft.AspNetCore.HttpOverrides;
using UCB_Hold.Server.Shared.Security;
using UCB_Hold.Server.Shared.Web;

namespace UCB_Hold.Server.Bootstrap;

public static class HttpPipelineRegistration
{
    private const string HttpsRedirectionKey = "HttpsRedirection:Enabled";

    public static IServiceCollection AddCookieSecurity(
        this IServiceCollection services,
        IHostEnvironment environment
    ) =>
        services.Configure<CookiePolicyOptions>(options =>
        {
            options.MinimumSameSitePolicy = SameSiteMode.Unspecified;
            options.HttpOnly = HttpOnlyPolicy.Always;
            options.Secure = environment.IsDevelopment()
                ? CookieSecurePolicy.SameAsRequest
                : CookieSecurePolicy.Always;
        });

    public static IServiceCollection AddProxyForwardedHeaders(this IServiceCollection services) =>
        services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders =
                ForwardedHeaders.XForwardedFor
                | ForwardedHeaders.XForwardedHost
                | ForwardedHeaders.XForwardedProto;
            options.KnownNetworks.Clear();
            options.KnownProxies.Clear();
        });

    public static WebApplication UseServerPipeline(this WebApplication app)
    {
        app.UseForwardedHeaders();
        app.UseCookiePolicy();
        if (RequiresHttps(app))
        {
            app.UseHsts();
            app.UseHttpsRedirection();
        }

        app.UseSecurityHeaders();
        app.UseCors(WebApiRegistration.FrontendCorsPolicy);
        app.UseExceptionHandler();
        if (app.Environment.IsDevelopment())
        {
            app.UseSwagger();
            app.UseSwaggerUI();
        }

        app.UseAuthentication();
        app.UseRateLimiter();
        app.UseAuthorization();
        app.MapControllers();
        app.MapHealthChecks(ApiPaths.Health).AllowAnonymous();
        return app.UseBackgroundJobs();
    }

    private static bool RequiresHttps(WebApplication app) =>
        !app.Environment.IsDevelopment() && app.Configuration.GetValue(HttpsRedirectionKey, true);
}
