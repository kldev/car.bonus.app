using Microsoft.AspNetCore.Diagnostics.HealthChecks;

namespace Calculations.Api.Health;

public static class HealthEndpoints
{
    /// <summary>The process runs (no checks).</summary>
    private const string Live = "/health/live";

    /// <summary>Takes requests: the database answers.</summary>
    public const string Ready = "/health/ready";

    public const string ReadyTag = "ready";

    extension(WebApplication app)
    {
        public void MapHealthEndpoints()
        {
            app.MapHealthChecks(Live, new HealthCheckOptions { Predicate = _ => false });
            app.MapHealthChecks(Ready, new HealthCheckOptions { Predicate = check => check.Tags.Contains(ReadyTag) });
        }
    }
}
