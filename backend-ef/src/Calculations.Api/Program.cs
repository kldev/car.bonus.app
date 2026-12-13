using Calculations.Api.Startup.Pipeline;
using Calculations.Api.Startup.Services;

var builder = WebApplication.CreateBuilder(args);
{
    builder.AddHrPersistence(); // SQL Server hrnet: DbContext, settings, payroll month lock
    builder.AddHrApplication(); // Mediator handlers, transaction per command, clock, current person
    builder.AddHrApi(); // JSON of the HTTP contract (same as the Quarkus API)
    builder.AddHrOpenApi(); // /openapi/v1.json
}

var app = builder.Build();
{
    await app.PrepareHrDatabaseAsync(); // EF migrations and demo data before the first request
    app.MapHrEndpoints();
}

await app.RunAsync();

/// <summary>Entry point; public for WebApplicationFactory in the API tests.</summary>
public partial class Program;
