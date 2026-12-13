using Calculations.Api.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Calculations.Api.Persistence.Configurations;

internal sealed class PayrollMonthConfiguration : IEntityTypeConfiguration<PayrollMonthEntity>
{
    public void Configure(EntityTypeBuilder<PayrollMonthEntity> builder)
    {
        builder.ToTable("payroll_month", HrDbContext.Schema, t =>
        {
            t.HasCheckConstraint("ck_hr_payroll_month_first_day", "DAY(month_start) = 1");
            t.HasCheckConstraint(
                "ck_hr_payroll_month_closed",
                "(closed_at IS NULL AND closed_by IS NULL) OR (closed_at IS NOT NULL AND closed_by IS NOT NULL)"
            );
        });
        builder.HasKey(m => m.MonthStart).HasName("pk_hr_payroll_month");
        builder.Property(m => m.MonthStart).ValueGeneratedNever();
        builder.Property(m => m.ClosedAt).AsUtcSeconds();
        builder.Property(m => m.ClosedBy).HasMaxLength(128);
    }
}

internal sealed class PayrollMonthLogConfiguration : IEntityTypeConfiguration<PayrollMonthLogEntity>
{
    public void Configure(EntityTypeBuilder<PayrollMonthLogEntity> builder)
    {
        builder.ToTable("payroll_month_log", HrDbContext.Schema, t =>
            t.HasCheckConstraint("ck_hr_payroll_month_log_action", "action_code IN ('calculated', 'closed', 'reopened')")
        );
        builder.HasKey(l => l.Id).HasName("pk_hr_payroll_month_log");
        builder.Property(l => l.Id).UseIdentityColumn();
        builder.Property(l => l.ActionCode).Ascii(20);
        builder.Property(l => l.ActedAt).AsUtcSeconds().HasDefaultValueSql(ColumnTypes.UtcNow, "df_hr_payroll_month_log_acted_at");
        builder.Property(l => l.ActedBy).AsLogin();
        builder.Property(l => l.Detail).HasMaxLength(400);

        builder
            .HasOne<PayrollMonthEntity>()
            .WithMany()
            .HasForeignKey(l => l.MonthStart)
            .HasConstraintName("fk_hr_payroll_month_log_month")
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasIndex(l => new { l.MonthStart, l.Id }, "ix_hr_payroll_month_log_month");
    }
}
