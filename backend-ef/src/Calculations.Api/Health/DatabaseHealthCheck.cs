using Calculations.Api.Persistence;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Calculations.Api.Health;

/// <summary>Ready only when the hrnet database answers - like /q/health/ready of the Quarkus backend (datasource check).</summary>
internal sealed class DatabaseHealthCheck(HrDbContext db) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default) =>
        await db.Database.CanConnectAsync(cancellationToken)
            ? HealthCheckResult.Healthy()
            : HealthCheckResult.Unhealthy("Database hrnet does not answer.");
}
