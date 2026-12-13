using Calculations.Api.Common;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;

namespace Calculations.Api.Health;

public static class HealthEndpoints
{
    public const string ReadyTag = "ready";

    extension(WebApplication app)
    {
        public void MapHealthEndpoints()
        {
            app.MapHealthChecks(ApiEndpoints.Health.Live, new HealthCheckOptions { Predicate = _ => false });
            app.MapHealthChecks(ApiEndpoints.Health.Ready, new HealthCheckOptions { Predicate = check => check.Tags.Contains(ReadyTag) });
        }
    }
}
