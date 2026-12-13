using Calculations.Api.Health;

namespace Calculations.Api.Startup.Services;

public static class HealthServices
{
    extension(WebApplicationBuilder builder)
    {
        /// <summary>Health checks for /health/live and /health/ready (Docker HEALTHCHECK, compose depends_on).</summary>
        public void AddHrHealth() =>
            builder.Services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("database", tags: [HealthEndpoints.ReadyTag]);
    }
}
