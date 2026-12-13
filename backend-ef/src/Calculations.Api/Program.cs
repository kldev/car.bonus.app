using Calculations.Api.Health;
using Calculations.Api.Startup.Pipeline;
using Calculations.Api.Startup.Services;

// the Docker HEALTHCHECK runs the app with this argument: no curl in the image
if (args is [HealthProbe.Argument])
    return await HealthProbe.RunAsync();

var builder = WebApplication.CreateBuilder(args);
{
    builder.AddHrPersistence(); // SQL Server hrnet: DbContext, settings, payroll month lock
    builder.AddHrApplication(); // Mediator handlers, transaction per command, clock, current person
    builder.AddHrApi(); // JSON of the HTTP contract (same as the Quarkus API)
    builder.AddHrOpenApi(); // /openapi/v1.json
    builder.AddHrHealth(); // /health/live, /health/ready (database)
}

var app = builder.Build();
{
    await app.PrepareHrDatabaseAsync(); // EF migrations and demo data before the first request
    app.MapHrEndpoints();
}

await app.RunAsync();
return 0;

/// <summary>Entry point; public for WebApplicationFactory in the API tests.</summary>
public partial class Program;
