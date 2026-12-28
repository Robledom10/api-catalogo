using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace semillero_catalogo_api.Features.Health;

/// <summary>
/// Liveness and readiness probes as ASP.NET Core health checks mapped as minimal
/// endpoints. They are not MVC actions, so they never go through
/// <c>UserAuthFilter</c> and carry no <c>[SkipUserAuth]</c> metadata, which means
/// <c>TrackingLoginMiddleware</c> does not write to <c>login_tracking</c>.
/// </summary>
public static class HealthExtensions
{
    public const string ReadyTag = "ready";

    public static IServiceCollection AddHealthFeature(this IServiceCollection services)
    {
        // Liveness runs no checks: it only proves the process answers.
        // Readiness runs the checks tagged "ready"; register dependency checks with that tag.
        services.AddHealthChecks();
        return services;
    }

    public static IEndpointRouteBuilder MapHealthFeature(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapHealthChecks("/health/live", new HealthCheckOptions
        {
            Predicate = _ => false
        });
        endpoints.MapHealthChecks("/health/ready", new HealthCheckOptions
        {
            Predicate = registration => registration.Tags.Contains(ReadyTag)
        });
        return endpoints;
    }
}
