using Calculations.Api.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Calculations.Api.Persistence.Configurations;

internal sealed class EmployeeConfiguration : IEntityTypeConfiguration<EmployeeEntity>
{
    public void Configure(EntityTypeBuilder<EmployeeEntity> builder)
    {
        builder.ToTable("employees", HrDbContext.Schema);
        builder.HasKey(e => e.Id).HasName("pk_hr_employees");
        builder.Property(e => e.Id).UseIdentityColumn();
        builder.Property(e => e.FullName).HasMaxLength(200);
    }
}

internal sealed class ProjectConfiguration : IEntityTypeConfiguration<ProjectEntity>
{
    public void Configure(EntityTypeBuilder<ProjectEntity> builder)
    {
        builder.ToTable("projects", HrDbContext.Schema, t =>
        {
            t.HasCheckConstraint("ck_hr_projects_code", "len(code) >= 2 AND code COLLATE Latin1_General_BIN2 NOT LIKE '%[^A-Z0-9-]%'");
            t.HasCheckConstraint("ck_hr_projects_name", "len(name) > 0");
        });
        builder.HasKey(p => p.Code).HasName("pk_hr_projects");
        builder.Property(p => p.Code).Ascii(20);
        builder.Property(p => p.Name).HasMaxLength(200);
        builder.Property(p => p.CreatedAt).AsUtcSeconds().HasDefaultValueSql(ColumnTypes.UtcNow, "df_hr_projects_created_at");
        builder.Property(p => p.CreatedBy).AsLogin();
    }
}

internal sealed class AssignmentConfiguration : IEntityTypeConfiguration<AssignmentEntity>
{
    public void Configure(EntityTypeBuilder<AssignmentEntity> builder)
    {
        builder.ToTable("assignments", HrDbContext.Schema, t =>
            t.HasCheckConstraint("ck_hr_assignments_dates", "end_date IS NULL OR end_date >= start_date")
        );
        builder.HasKey(a => a.Id).HasName("pk_hr_assignments");
        builder.Property(a => a.Id).UseIdentityColumn();
        builder.Property(a => a.ProjectCode).Ascii(20);

        builder
            .HasOne<EmployeeEntity>()
            .WithMany()
            .HasForeignKey(a => a.EmployeeId)
            .HasConstraintName("fk_hr_assignments_employee")
            .OnDelete(DeleteBehavior.NoAction);
        builder
            .HasOne<ProjectEntity>()
            .WithMany()
            .HasForeignKey(a => a.ProjectCode)
            .HasConstraintName("fk_hr_assignments_project")
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasIndex(a => new { a.EmployeeId, a.StartDate }, "ix_hr_assignments_employee").IncludeProperties(a => a.EndDate);
        builder
            .HasIndex(a => new { a.ProjectCode, a.StartDate }, "ix_hr_assignments_project")
            .IncludeProperties(a => new { a.EmployeeId, a.EndDate });
    }
}
