using Calculations.Api.Persistence.Views;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Calculations.Api.Persistence.Configurations;

// Views are created by the ReadViews migration (SQL); EF only reads them, so no table is generated for these types.

internal sealed class CarStatusPeriodViewConfiguration : IEntityTypeConfiguration<CarStatusPeriodView>
{
    public void Configure(EntityTypeBuilder<CarStatusPeriodView> builder)
    {
        builder.HasNoKey().ToView("car_status_periods", HrDbContext.Schema);
        builder.Property(v => v.CarCode).AsCarCode();
    }
}

internal sealed class EmployeeListViewConfiguration : IEntityTypeConfiguration<EmployeeListView>
{
    public void Configure(EntityTypeBuilder<EmployeeListView> builder) => builder.HasNoKey().ToView("employees_list", HrDbContext.Schema);
}

internal sealed class ProjectListViewConfiguration : IEntityTypeConfiguration<ProjectListView>
{
    public void Configure(EntityTypeBuilder<ProjectListView> builder) => builder.HasNoKey().ToView("projects_list", HrDbContext.Schema);
}

internal sealed class AssignmentListViewConfiguration : IEntityTypeConfiguration<AssignmentListView>
{
    public void Configure(EntityTypeBuilder<AssignmentListView> builder) =>
        builder.HasNoKey().ToView("assignments_list", HrDbContext.Schema);
}

internal sealed class CarBonusMonthListViewConfiguration : IEntityTypeConfiguration<CarBonusMonthListView>
{
    public void Configure(EntityTypeBuilder<CarBonusMonthListView> builder)
    {
        builder.HasNoKey().ToView("car_bonus_month_list", HrDbContext.Schema);
        builder.Property(v => v.BonusEur).AsEur();
        builder.Property(v => v.DeductionEur).AsEur();
        builder.Property(v => v.TotalEur).AsEur();
    }
}

internal sealed class CarBonusDayListViewConfiguration : IEntityTypeConfiguration<CarBonusDayListView>
{
    public void Configure(EntityTypeBuilder<CarBonusDayListView> builder)
    {
        builder.HasNoKey().ToView("car_bonus_day_list", HrDbContext.Schema);
        builder.Property(v => v.CarCode).AsCarCode();
        builder.Property(v => v.AmountEur).AsEur();
    }
}

internal sealed class PayrollMonthListViewConfiguration : IEntityTypeConfiguration<PayrollMonthListView>
{
    public void Configure(EntityTypeBuilder<PayrollMonthListView> builder)
    {
        builder.HasNoKey().ToView("payroll_month_list", HrDbContext.Schema);
        builder.Property(v => v.TotalEur).HasPrecision(38, 2);
    }
}

internal sealed class PayrollMonthLogListViewConfiguration : IEntityTypeConfiguration<PayrollMonthLogListView>
{
    public void Configure(EntityTypeBuilder<PayrollMonthLogListView> builder) =>
        builder.HasNoKey().ToView("payroll_month_log_list", HrDbContext.Schema);
}
