using Calculations.Api.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Calculations.Api.Persistence.Configurations;

internal sealed class CalendarDayConfiguration : IEntityTypeConfiguration<CalendarDayEntity>
{
    public void Configure(EntityTypeBuilder<CalendarDayEntity> builder)
    {
        builder.ToTable("calendar", "dbo");
        builder.HasKey(c => c.DayDate).HasName("pk_calendar");
        builder.Property(c => c.DayDate).ValueGeneratedNever();
        builder.Property(c => c.HolidayName).HasMaxLength(100);
    }
}

internal sealed class CarStatusChangeConfiguration : IEntityTypeConfiguration<CarStatusChangeEntity>
{
    public void Configure(EntityTypeBuilder<CarStatusChangeEntity> builder)
    {
        builder.ToTable("car_status_changes", HrDbContext.Schema, t =>
        {
            t.HasCheckConstraint("ck_hr_car_status_changes_code", "car_code IN ('COMPANY_CAR', 'OWN_CAR', 'NONE')");
            t.HasCheckConstraint(
                "ck_hr_car_status_changes_plate",
                "(car_code = 'NONE' AND plate_no IS NULL) OR (car_code <> 'NONE' AND plate_no IS NOT NULL)"
            );
        });
        builder.HasKey(c => new { c.EmployeeId, c.EffectiveFrom }).HasName("pk_hr_car_status_changes");
        builder.Property(c => c.CarCode).AsCarCode();
        builder.Property(c => c.PlateNo).IsUnicode(false).HasMaxLength(15);
        builder.Property(c => c.RecordedAt).AsUtcSeconds().HasDefaultValueSql(ColumnTypes.UtcNow, "df_hr_car_status_changes_recorded_at");
        builder.Property(c => c.RecordedBy).AsLogin();

        builder
            .HasOne<EmployeeEntity>()
            .WithMany()
            .HasForeignKey(c => c.EmployeeId)
            .HasConstraintName("fk_hr_car_status_changes_employee")
            .OnDelete(DeleteBehavior.NoAction);
    }
}

internal sealed class CarRateConfiguration : IEntityTypeConfiguration<CarRateEntity>
{
    public void Configure(EntityTypeBuilder<CarRateEntity> builder)
    {
        builder.ToTable("car_rates", HrDbContext.Schema, t =>
        {
            t.HasCheckConstraint("ck_hr_car_rates_code", "rate_code IN ('OWN_CAR', 'COMPANY_CAR')");
            t.HasCheckConstraint("ck_hr_car_rates_dates", "valid_to IS NULL OR valid_to >= valid_from");
        });
        builder.HasKey(r => new { r.RateCode, r.ValidFrom }).HasName("pk_hr_car_rates");
        builder.Property(r => r.RateCode).AsCarCode();
        builder.Property(r => r.AmountEur).AsEur();
    }
}

internal sealed class CarBonusMonthConfiguration : IEntityTypeConfiguration<CarBonusMonthEntity>
{
    public void Configure(EntityTypeBuilder<CarBonusMonthEntity> builder)
    {
        builder.ToTable("car_bonus_month", HrDbContext.Schema, t =>
        {
            t.HasCheckConstraint(
                "ck_hr_car_bonus_month_days",
                "project_days = own_car_days + company_car_days + no_car_days AND own_car_days >= 0 AND company_car_days >= 0 AND no_car_days >= 0"
            );
            t.HasCheckConstraint(
                "ck_hr_car_bonus_month_amounts",
                "bonus_eur >= 0 AND deduction_eur >= 0 AND total_eur = bonus_eur - deduction_eur"
            );
        });
        builder.HasKey(m => new { m.MonthStart, m.EmployeeId }).HasName("pk_hr_car_bonus_month");
        builder.Property(m => m.BonusEur).AsEur();
        builder.Property(m => m.DeductionEur).AsEur();
        builder.Property(m => m.TotalEur).AsEur();
        builder.Property(m => m.CalculatedAt).AsUtcSeconds().HasDefaultValueSql(ColumnTypes.UtcNow, "df_hr_car_bonus_month_calculated_at");
        builder.Property(m => m.CalculatedBy).AsLogin();

        builder
            .HasOne<PayrollMonthEntity>()
            .WithMany()
            .HasForeignKey(m => m.MonthStart)
            .HasConstraintName("fk_hr_car_bonus_month_month")
            .OnDelete(DeleteBehavior.NoAction);
        builder
            .HasOne<EmployeeEntity>()
            .WithMany()
            .HasForeignKey(m => m.EmployeeId)
            .HasConstraintName("fk_hr_car_bonus_month_employee")
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasIndex(m => new { m.EmployeeId, m.MonthStart }, "ix_hr_car_bonus_month_employee");
    }
}

internal sealed class CarBonusDayConfiguration : IEntityTypeConfiguration<CarBonusDayEntity>
{
    public void Configure(EntityTypeBuilder<CarBonusDayEntity> builder)
    {
        builder.ToTable("car_bonus_day", HrDbContext.Schema, t =>
        {
            t.HasCheckConstraint("ck_hr_car_bonus_day_code", "car_code IN ('OWN_CAR', 'COMPANY_CAR', 'NONE')");
            t.HasCheckConstraint("ck_hr_car_bonus_day_in_month", "day_date >= month_start AND day_date <= EOMONTH(month_start)");
            t.HasCheckConstraint("ck_hr_car_bonus_day_none_zero", "car_code <> 'NONE' OR amount_eur = 0");
        });
        builder
            .HasKey(d => new
            {
                d.MonthStart,
                d.EmployeeId,
                d.DayDate,
            })
            .HasName("pk_hr_car_bonus_day");
        builder.Property(d => d.CarCode).AsCarCode();
        builder.Property(d => d.AmountEur).AsEur();

        builder
            .HasOne<CarBonusMonthEntity>()
            .WithMany()
            .HasForeignKey(d => new { d.MonthStart, d.EmployeeId })
            .HasConstraintName("fk_hr_car_bonus_day_month")
            .OnDelete(DeleteBehavior.Cascade);
    }
}
