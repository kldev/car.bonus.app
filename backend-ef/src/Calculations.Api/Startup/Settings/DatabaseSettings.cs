namespace Calculations.Api.Startup.Settings;

/// <summary>Settings of the "Database" section (connection string: ConnectionStrings:Hr).</summary>
public sealed class DatabaseSettings
{
    public const string Section = "Database";

    /// <summary>Apply pending EF migrations when the app starts (like quarkus.flyway.migrate-at-start).</summary>
    public bool MigrateOnStartup { get; init; } = true;

    /// <summary>Insert the article's demo data into an empty database (Development and tests only, like db/demo in Quarkus).</summary>
    public bool SeedDemoData { get; init; }
}
