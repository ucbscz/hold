namespace UCB_Hold.Server.Shared.Observability;

public static class ObservabilityRegistration
{
    public static IServiceCollection AddObservability(this IServiceCollection services)
    {
        services.AddProblemDetails(options =>
            options.CustomizeProblemDetails = context =>
                context.ProblemDetails.Extensions[ErrorTrace.ExtensionName] = ErrorTrace.Of(context.HttpContext)
        );
        services.AddExceptionHandler<ExceptionHandler>();
        return services;
    }
}
