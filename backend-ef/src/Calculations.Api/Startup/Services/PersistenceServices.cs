using Calculations.Api.Persistence;
using Calculations.Api.Startup.Settings;
using Microsoft.EntityFrameworkCore;

namespace Calculations.Api.Startup.Services;

public static class PersistenceServices
{
    extension(WebApplicationBuilder builder)
    {
        /// <summary>SQL Server database hrnet through EF Core: the DbContext, its settings and the payroll month lock.</summary>
        public void AddHrPersistence()
        {
            var connectionString = builder.Configuration.GetConnectionString("Hr")
                ?? throw new InvalidOperationException("Missing connection string ConnectionStrings:Hr (env ConnectionStrings__Hr).");

            builder.Services.AddOptions<DatabaseSettings>().BindConfiguration(DatabaseSettings.Section).ValidateOnStart();
            builder.Services.AddDbContext<HrDbContext>(options =>
                options.UseSqlServer(connectionString, sql => sql.MigrationsHistoryTable("__ef_migrations_history", HrDbContext.Schema))
            );
            builder.Services.AddScoped<PayrollMonthStore>();
        }
    }
}
