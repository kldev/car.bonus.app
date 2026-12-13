using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Testcontainers.MsSql;

namespace Calculations.Api.Tests;

/// <summary>
/// The API on a real SQL Server in a container (the same image as infrastructure/docker-compose.yml): the app migrates
/// the hrnet database and inserts the article's demo data at start, like Quarkus Dev Services + Flyway db/demo.
/// One container and one host for every test class in <see cref="ApiTestGroup"/>.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly MsSqlContainer _database = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2025-latest").Build();

    public async ValueTask InitializeAsync() => await _database.StartAsync();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        var connectionString = new SqlConnectionStringBuilder(_database.GetConnectionString())
        {
            InitialCatalog = "hrnet",
        }.ConnectionString;
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Hr", connectionString);
        builder.UseSetting("Database:SeedDemoData", "true");
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _database.DisposeAsync();
    }
}

[CollectionDefinition(Name)]
public sealed class ApiTestGroup : ICollectionFixture<ApiFactory>
{
    public const string Name = "api";
}
