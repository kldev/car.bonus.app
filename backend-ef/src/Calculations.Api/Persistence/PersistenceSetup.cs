using Microsoft.EntityFrameworkCore;

namespace Calculations.Api.Persistence;

/// <summary>Settings of the "Database" section.</summary>
public sealed class DatabaseOptions
{
    public const string Section = "Database";

    /// <summary>Apply pending EF migrations when the app starts (like quarkus.flyway.migrate-at-start).</summary>
    public bool MigrateOnStartup { get; init; } = true;

    /// <summary>Insert the article's demo data into an empty database (Development and tests only, like db/demo in Quarkus).</summary>
    public bool SeedDemoData { get; init; }
}

internal static class PersistenceSetup
{
    public static void AddPersistence(this WebApplicationBuilder builder)
    {
        var connectionString = builder.Configuration.GetConnectionString("Hr")
            ?? throw new InvalidOperationException("Missing connection string ConnectionStrings:Hr (env ConnectionStrings__Hr).");

        builder.Services.AddOptions<DatabaseOptions>().BindConfiguration(DatabaseOptions.Section).ValidateOnStart();
        builder.Services.AddDbContext<HrDbContext>(options =>
            options.UseSqlServer(connectionString, sql => sql.MigrationsHistoryTable("__ef_migrations_history", HrDbContext.Schema))
        );
    }

    /// <summary>Migrates the database and, when configured, inserts the demo data.</summary>
    public static async Task PrepareDatabaseAsync(this WebApplication app)
    {
        var options = app.Configuration.GetSection(DatabaseOptions.Section).Get<DatabaseOptions>() ?? new DatabaseOptions();
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HrDbContext>();

        if (options.MigrateOnStartup)
            await db.Database.MigrateAsync();
        if (options.SeedDemoData)
            await DemoData.SeedAsync(db);
    }
}
