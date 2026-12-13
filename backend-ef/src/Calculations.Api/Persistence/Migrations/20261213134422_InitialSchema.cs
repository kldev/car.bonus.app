using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Calculations.Api.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261213134422_InitialSchema : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(name: "hr");

        migrationBuilder.EnsureSchema(name: "dbo");

        migrationBuilder.CreateTable(
            name: "calendar",
            schema: "dbo",
            columns: table => new
            {
                day_date = table.Column<DateOnly>(type: "date", nullable: false),
                is_working_day = table.Column<bool>(type: "bit", nullable: false),
                holiday_name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_calendar", x => x.day_date);
            }
        );

        migrationBuilder.CreateTable(
            name: "car_rates",
            schema: "hr",
            columns: table => new
            {
                rate_code = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                valid_from = table.Column<DateOnly>(type: "date", nullable: false),
                valid_to = table.Column<DateOnly>(type: "date", nullable: true),
                amount_eur = table.Column<decimal>(type: "decimal(9,2)", precision: 9, scale: 2, nullable: false),
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_hr_car_rates", x => new { x.rate_code, x.valid_from });
                table.CheckConstraint("ck_hr_car_rates_code", "rate_code IN ('OWN_CAR', 'COMPANY_CAR')");
                table.CheckConstraint("ck_hr_car_rates_dates", "valid_to IS NULL OR valid_to >= valid_from");
            }
        );

        migrationBuilder.CreateTable(
            name: "employees",
            schema: "hr",
            columns: table => new
            {
                id = table.Column<int>(type: "int", nullable: false).Annotation("SqlServer:Identity", "1, 1"),
                full_name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_hr_employees", x => x.id);
            }
        );

        migrationBuilder.CreateTable(
            name: "payroll_month",
            schema: "hr",
            columns: table => new
            {
                month_start = table.Column<DateOnly>(type: "date", nullable: false),
                closed_at = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                closed_by = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_hr_payroll_month", x => x.month_start);
                table.CheckConstraint(
                    "ck_hr_payroll_month_closed",
                    "(closed_at IS NULL AND closed_by IS NULL) OR (closed_at IS NOT NULL AND closed_by IS NOT NULL)"
                );
                table.CheckConstraint("ck_hr_payroll_month_first_day", "DAY(month_start) = 1");
            }
        );

        migrationBuilder.CreateTable(
            name: "projects",
            schema: "hr",
            columns: table => new
            {
                code = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                created_at = table
                    .Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "sysutcdatetime()")
                    .Annotation("Relational:DefaultConstraintName", "df_hr_projects_created_at"),
                created_by = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_hr_projects", x => x.code);
                table.CheckConstraint("ck_hr_projects_code", "len(code) >= 2 AND code COLLATE Latin1_General_BIN2 NOT LIKE '%[^A-Z0-9-]%'");
                table.CheckConstraint("ck_hr_projects_name", "len(name) > 0");
            }
        );

        migrationBuilder.CreateTable(
            name: "car_status_changes",
            schema: "hr",
            columns: table => new
            {
                employee_id = table.Column<int>(type: "int", nullable: false),
                effective_from = table.Column<DateOnly>(type: "date", nullable: false),
                car_code = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                plate_no = table.Column<string>(type: "varchar(15)", unicode: false, maxLength: 15, nullable: true),
                recorded_at = table
                    .Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "sysutcdatetime()")
                    .Annotation("Relational:DefaultConstraintName", "df_hr_car_status_changes_recorded_at"),
                recorded_by = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_hr_car_status_changes", x => new { x.employee_id, x.effective_from });
                table.CheckConstraint("ck_hr_car_status_changes_code", "car_code IN ('COMPANY_CAR', 'OWN_CAR', 'NONE')");
                table.CheckConstraint(
                    "ck_hr_car_status_changes_plate",
                    "(car_code = 'NONE' AND plate_no IS NULL) OR (car_code <> 'NONE' AND plate_no IS NOT NULL)"
                );
                table.ForeignKey(
                    name: "fk_hr_car_status_changes_employee",
                    column: x => x.employee_id,
                    principalSchema: "hr",
                    principalTable: "employees",
                    principalColumn: "id"
                );
            }
        );

        migrationBuilder.CreateTable(
            name: "car_bonus_month",
            schema: "hr",
            columns: table => new
            {
                month_start = table.Column<DateOnly>(type: "date", nullable: false),
                employee_id = table.Column<int>(type: "int", nullable: false),
                project_days = table.Column<short>(type: "smallint", nullable: false),
                own_car_days = table.Column<short>(type: "smallint", nullable: false),
                company_car_days = table.Column<short>(type: "smallint", nullable: false),
                no_car_days = table.Column<short>(type: "smallint", nullable: false),
                bonus_eur = table.Column<decimal>(type: "decimal(9,2)", precision: 9, scale: 2, nullable: false),
                deduction_eur = table.Column<decimal>(type: "decimal(9,2)", precision: 9, scale: 2, nullable: false),
                total_eur = table.Column<decimal>(type: "decimal(9,2)", precision: 9, scale: 2, nullable: false),
                calculated_at = table
                    .Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "sysutcdatetime()")
                    .Annotation("Relational:DefaultConstraintName", "df_hr_car_bonus_month_calculated_at"),
                calculated_by = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_hr_car_bonus_month", x => new { x.month_start, x.employee_id });
                table.CheckConstraint(
                    "ck_hr_car_bonus_month_amounts",
                    "bonus_eur >= 0 AND deduction_eur >= 0 AND total_eur = bonus_eur - deduction_eur"
                );
                table.CheckConstraint(
                    "ck_hr_car_bonus_month_days",
                    "project_days = own_car_days + company_car_days + no_car_days AND own_car_days >= 0 AND company_car_days >= 0 AND no_car_days >= 0"
                );
                table.ForeignKey(
                    name: "fk_hr_car_bonus_month_employee",
                    column: x => x.employee_id,
                    principalSchema: "hr",
                    principalTable: "employees",
                    principalColumn: "id"
                );
                table.ForeignKey(
                    name: "fk_hr_car_bonus_month_month",
                    column: x => x.month_start,
                    principalSchema: "hr",
                    principalTable: "payroll_month",
                    principalColumn: "month_start"
                );
            }
        );

        migrationBuilder.CreateTable(
            name: "payroll_month_log",
            schema: "hr",
            columns: table => new
            {
                id = table.Column<int>(type: "int", nullable: false).Annotation("SqlServer:Identity", "1, 1"),
                month_start = table.Column<DateOnly>(type: "date", nullable: false),
                action_code = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                acted_at = table
                    .Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "sysutcdatetime()")
                    .Annotation("Relational:DefaultConstraintName", "df_hr_payroll_month_log_acted_at"),
                acted_by = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                detail = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: true),
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_hr_payroll_month_log", x => x.id);
                table.CheckConstraint("ck_hr_payroll_month_log_action", "action_code IN ('calculated', 'closed', 'reopened')");
                table.ForeignKey(
                    name: "fk_hr_payroll_month_log_month",
                    column: x => x.month_start,
                    principalSchema: "hr",
                    principalTable: "payroll_month",
                    principalColumn: "month_start"
                );
            }
        );

        migrationBuilder.CreateTable(
            name: "assignments",
            schema: "hr",
            columns: table => new
            {
                id = table.Column<int>(type: "int", nullable: false).Annotation("SqlServer:Identity", "1, 1"),
                employee_id = table.Column<int>(type: "int", nullable: false),
                project_code = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                start_date = table.Column<DateOnly>(type: "date", nullable: false),
                end_date = table.Column<DateOnly>(type: "date", nullable: true),
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_hr_assignments", x => x.id);
                table.CheckConstraint("ck_hr_assignments_dates", "end_date IS NULL OR end_date >= start_date");
                table.ForeignKey(
                    name: "fk_hr_assignments_employee",
                    column: x => x.employee_id,
                    principalSchema: "hr",
                    principalTable: "employees",
                    principalColumn: "id"
                );
                table.ForeignKey(
                    name: "fk_hr_assignments_project",
                    column: x => x.project_code,
                    principalSchema: "hr",
                    principalTable: "projects",
                    principalColumn: "code"
                );
            }
        );

        migrationBuilder.CreateTable(
            name: "car_bonus_day",
            schema: "hr",
            columns: table => new
            {
                month_start = table.Column<DateOnly>(type: "date", nullable: false),
                employee_id = table.Column<int>(type: "int", nullable: false),
                day_date = table.Column<DateOnly>(type: "date", nullable: false),
                car_code = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                amount_eur = table.Column<decimal>(type: "decimal(9,2)", precision: 9, scale: 2, nullable: false),
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_hr_car_bonus_day", x => new
                {
                    x.month_start,
                    x.employee_id,
                    x.day_date,
                });
                table.CheckConstraint("ck_hr_car_bonus_day_code", "car_code IN ('OWN_CAR', 'COMPANY_CAR', 'NONE')");
                table.CheckConstraint("ck_hr_car_bonus_day_in_month", "day_date >= month_start AND day_date <= EOMONTH(month_start)");
                table.CheckConstraint("ck_hr_car_bonus_day_none_zero", "car_code <> 'NONE' OR amount_eur = 0");
                table.ForeignKey(
                    name: "fk_hr_car_bonus_day_month",
                    columns: x => new { x.month_start, x.employee_id },
                    principalSchema: "hr",
                    principalTable: "car_bonus_month",
                    principalColumns: new[] { "month_start", "employee_id" },
                    onDelete: ReferentialAction.Cascade
                );
            }
        );

        migrationBuilder
            .CreateIndex(
                name: "ix_hr_assignments_employee",
                schema: "hr",
                table: "assignments",
                columns: new[] { "employee_id", "start_date" }
            )
            .Annotation("SqlServer:Include", new[] { "end_date" });

        migrationBuilder
            .CreateIndex(
                name: "ix_hr_assignments_project",
                schema: "hr",
                table: "assignments",
                columns: new[] { "project_code", "start_date" }
            )
            .Annotation("SqlServer:Include", new[] { "employee_id", "end_date" });

        migrationBuilder.CreateIndex(
            name: "ix_hr_car_bonus_month_employee",
            schema: "hr",
            table: "car_bonus_month",
            columns: new[] { "employee_id", "month_start" }
        );

        migrationBuilder.CreateIndex(
            name: "ix_hr_payroll_month_log_month",
            schema: "hr",
            table: "payroll_month_log",
            columns: new[] { "month_start", "id" }
        );
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "assignments", schema: "hr");

        migrationBuilder.DropTable(name: "calendar", schema: "dbo");

        migrationBuilder.DropTable(name: "car_bonus_day", schema: "hr");

        migrationBuilder.DropTable(name: "car_rates", schema: "hr");

        migrationBuilder.DropTable(name: "car_status_changes", schema: "hr");

        migrationBuilder.DropTable(name: "payroll_month_log", schema: "hr");

        migrationBuilder.DropTable(name: "projects", schema: "hr");

        migrationBuilder.DropTable(name: "car_bonus_month", schema: "hr");

        migrationBuilder.DropTable(name: "employees", schema: "hr");

        migrationBuilder.DropTable(name: "payroll_month", schema: "hr");
    }
}
