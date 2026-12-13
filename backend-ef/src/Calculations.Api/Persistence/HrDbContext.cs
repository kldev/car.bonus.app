using System.Text;
using Calculations.Api.Persistence.Entities;
using Calculations.Api.Persistence.Views;
using Microsoft.EntityFrameworkCore;

namespace Calculations.Api.Persistence;

/// <summary>
/// The hrnet database: the same schema as the Quarkus backend's Flyway migrations (schema hr + dbo.calendar),
/// created here by EF migrations. Tables are written through the entities, the hr.*_list views are read-only.
/// </summary>
public sealed class HrDbContext(DbContextOptions<HrDbContext> options) : DbContext(options)
{
    public const string Schema = "hr";

    public DbSet<CalendarDayEntity> Calendar => Set<CalendarDayEntity>();
    public DbSet<EmployeeEntity> Employees => Set<EmployeeEntity>();
    public DbSet<ProjectEntity> Projects => Set<ProjectEntity>();
    public DbSet<AssignmentEntity> Assignments => Set<AssignmentEntity>();
    public DbSet<CarStatusChangeEntity> CarStatusChanges => Set<CarStatusChangeEntity>();
    public DbSet<CarRateEntity> CarRates => Set<CarRateEntity>();
    public DbSet<PayrollMonthEntity> PayrollMonths => Set<PayrollMonthEntity>();
    public DbSet<PayrollMonthLogEntity> PayrollMonthLog => Set<PayrollMonthLogEntity>();
    public DbSet<CarBonusMonthEntity> CarBonusMonths => Set<CarBonusMonthEntity>();
    public DbSet<CarBonusDayEntity> CarBonusDays => Set<CarBonusDayEntity>();

    public DbSet<CarStatusPeriodView> CarStatusPeriods => Set<CarStatusPeriodView>();
    public DbSet<EmployeeListView> EmployeesList => Set<EmployeeListView>();
    public DbSet<ProjectListView> ProjectsList => Set<ProjectListView>();
    public DbSet<AssignmentListView> AssignmentsList => Set<AssignmentListView>();
    public DbSet<CarBonusMonthListView> CarBonusMonthList => Set<CarBonusMonthListView>();
    public DbSet<CarBonusDayListView> CarBonusDayList => Set<CarBonusDayListView>();
    public DbSet<PayrollMonthListView> PayrollMonthList => Set<PayrollMonthListView>();
    public DbSet<PayrollMonthLogListView> PayrollMonthLogList => Set<PayrollMonthLogListView>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(HrDbContext).Assembly);

        // The schema uses snake_case column names (full_name, effective_from); C# keeps PascalCase properties.
        foreach (var entity in modelBuilder.Model.GetEntityTypes())
        {
            foreach (var property in entity.GetProperties())
                property.SetColumnName(ToSnakeCase(property.Name));
        }
    }

    private static string ToSnakeCase(string name)
    {
        var text = new StringBuilder(name.Length + 8);
        for (var i = 0; i < name.Length; i++)
        {
            if (char.IsUpper(name[i]) && i > 0)
                text.Append('_');
            text.Append(char.ToLowerInvariant(name[i]));
        }
        return text.ToString();
    }
}
