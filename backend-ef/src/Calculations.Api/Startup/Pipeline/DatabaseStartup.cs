using Calculations.Api.Persistence;
using Calculations.Api.Startup.Settings;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Calculations.Api.Startup.Pipeline;

public static class DatabaseStartup
{
    extension(WebApplication app)
    {
        /// <summary>Before the app takes requests: migrates the database and, when configured, inserts the demo data.</summary>
        public async Task PrepareHrDatabaseAsync()
        {
            var settings = app.Services.GetRequiredService<IOptions<DatabaseSettings>>().Value;
            await using var scope = app.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<HrDbContext>();

            if (settings.MigrateOnStartup)
                await db.Database.MigrateAsync();
            if (settings.SeedDemoData)
                await DemoData.SeedAsync(db);
        }
    }
}
