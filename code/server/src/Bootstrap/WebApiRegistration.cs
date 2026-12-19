using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;
using UCB_Hold.Server.Shared.Configuration;
using UCB_Hold.Server.Shared.Observability;

namespace UCB_Hold.Server.Bootstrap;

public static class WebApiRegistration
{
    public const string FrontendCorsPolicy = "AllowFrontend";

    private const string BearerScheme = "Bearer";

    public static IServiceCollection AddWebApi(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        var allowedOrigins = AllowedOrigins(configuration);
        services
            .AddControllers()
            .AddJsonOptions(options => options.JsonSerializerOptions.PropertyNamingPolicy = null);
        services.AddCors(options =>
            options.AddPolicy(
                FrontendCorsPolicy,
                cors => cors
                    .WithOrigins(allowedOrigins)
                    .AllowAnyMethod()
                    .AllowAnyHeader()
                    .AllowCredentials()
            )
        );
        services.AddEndpointsApiExplorer();
        services.AddObservability();
        services.AddSwaggerGen(AddBearerAuthentication);
        services.AddHealthChecks();
        return services;
    }

    private static string[] AllowedOrigins(IConfiguration configuration) =>
        configuration.GetSection(ConfigurationKeys.AllowedOrigins).Get<string[]>() ?? [];

    private static void AddBearerAuthentication(SwaggerGenOptions options)
    {
        options.AddSecurityDefinition(
            BearerScheme,
            new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                Description = "Paste your JWT access token here",
            }
        );
        options.AddSecurityRequirement(
            new OpenApiSecurityRequirement
            {
                {
                    new OpenApiSecurityScheme
                    {
                        Reference = new OpenApiReference
                        {
                            Type = ReferenceType.SecurityScheme,
                            Id = BearerScheme,
                        },
                    },
                    Array.Empty<string>()
                },
            }
        );
    }
}
