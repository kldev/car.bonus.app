using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Calculations.Api.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261213134427_ReadViews : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // Read views - the same definitions as R__10_view_hr_*.sql in the Quarkus backend.
        migrationBuilder.Sql(
            """
            CREATE OR ALTER VIEW hr.assignments_list
            AS
            SELECT a.id, a.employee_id, e.full_name, a.project_code, p.name AS project_name, a.start_date, a.end_date
            FROM hr.assignments AS a
            JOIN hr.employees AS e ON e.id = a.employee_id
            JOIN hr.projects AS p ON p.code = a.project_code;
            """
        );

        migrationBuilder.Sql(
            """
            CREATE OR ALTER VIEW hr.car_bonus_day_list
            AS
            SELECT d.month_start, d.employee_id, d.day_date, c.is_working_day, c.holiday_name, d.car_code, d.amount_eur
            FROM hr.car_bonus_day AS d
            JOIN dbo.calendar AS c ON c.day_date = d.day_date;
            """
        );

        migrationBuilder.Sql(
            """
            CREATE OR ALTER VIEW hr.car_bonus_month_list
            AS
            SELECT b.month_start, b.employee_id, e.full_name,
                   b.project_days, b.own_car_days, b.company_car_days, b.no_car_days,
                   b.bonus_eur, b.deduction_eur, b.total_eur,
                   b.calculated_at, b.calculated_by,
                   CAST(IIF(m.closed_at IS NULL, 0, 1) AS bit) AS is_closed
            FROM hr.car_bonus_month AS b
            JOIN hr.employees AS e ON e.id = b.employee_id
            JOIN hr.payroll_month AS m ON m.month_start = b.month_start;
            """
        );

        migrationBuilder.Sql(
            """
            CREATE OR ALTER VIEW hr.car_status_periods
            AS
            SELECT employee_id, car_code, plate_no,
                   effective_from AS valid_from,
                   DATEADD(day, -1, LEAD(effective_from) OVER (PARTITION BY employee_id ORDER BY effective_from)) AS valid_to
            FROM hr.car_status_changes;
            """
        );

        migrationBuilder.Sql(
            """
            CREATE OR ALTER VIEW hr.employees_list
            AS
            SELECT e.id, e.full_name,
                   COUNT(a.id) AS assignment_count,
                   COUNT(CASE WHEN a.end_date IS NULL OR a.end_date >= CAST(sysutcdatetime() AS date) THEN a.id END) AS active_assignment_count
            FROM hr.employees AS e
            LEFT JOIN hr.assignments AS a ON a.employee_id = e.id
            GROUP BY e.id, e.full_name;
            """
        );

        migrationBuilder.Sql(
            """
            CREATE OR ALTER VIEW hr.payroll_month_list
            AS
            SELECT m.month_start, m.closed_at, m.closed_by,
                   CAST(IIF(m.closed_at IS NULL, 0, 1) AS bit) AS is_closed,
                   COUNT_BIG(b.employee_id)                    AS employee_count,
                   ISNULL(SUM(b.total_eur), 0)                 AS total_eur
            FROM hr.payroll_month AS m
            LEFT JOIN hr.car_bonus_month AS b ON b.month_start = m.month_start
            GROUP BY m.month_start, m.closed_at, m.closed_by;
            """
        );

        migrationBuilder.Sql(
            """
            CREATE OR ALTER VIEW hr.payroll_month_log_list
            AS
            SELECT id, month_start, action_code, acted_at, acted_by, detail
            FROM hr.payroll_month_log;
            """
        );

        migrationBuilder.Sql(
            """
            CREATE OR ALTER VIEW hr.projects_list
            AS
            SELECT p.code, p.name, p.created_at, p.created_by,
                   COUNT(DISTINCT a.employee_id) AS employee_count,
                   COUNT(DISTINCT CASE WHEN a.end_date IS NULL OR a.end_date >= CAST(sysutcdatetime() AS date) THEN a.employee_id END) AS active_employee_count
            FROM hr.projects AS p
            LEFT JOIN hr.assignments AS a ON a.project_code = p.code
            GROUP BY p.code, p.name, p.created_at, p.created_by;
            """
        );
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("DROP VIEW IF EXISTS hr.assignments_list;");
        migrationBuilder.Sql("DROP VIEW IF EXISTS hr.car_bonus_day_list;");
        migrationBuilder.Sql("DROP VIEW IF EXISTS hr.car_bonus_month_list;");
        migrationBuilder.Sql("DROP VIEW IF EXISTS hr.car_status_periods;");
        migrationBuilder.Sql("DROP VIEW IF EXISTS hr.employees_list;");
        migrationBuilder.Sql("DROP VIEW IF EXISTS hr.payroll_month_list;");
        migrationBuilder.Sql("DROP VIEW IF EXISTS hr.payroll_month_log_list;");
        migrationBuilder.Sql("DROP VIEW IF EXISTS hr.projects_list;");
    }
}
