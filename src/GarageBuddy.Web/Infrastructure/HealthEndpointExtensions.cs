using Microsoft.AspNetCore.Diagnostics.HealthChecks;

namespace GarageBuddy.Web.Infrastructure;

internal static class HealthEndpointExtensions
{
    /// <summary>"live" answers as long as the program runs, "ready" only when it can also do its work.</summary>
    public static void MapHealthEndpoints(this WebApplication app)
    {
        app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false }).ShortCircuit();
        app.MapHealthChecks("/health/ready").ShortCircuit();
    }
}
