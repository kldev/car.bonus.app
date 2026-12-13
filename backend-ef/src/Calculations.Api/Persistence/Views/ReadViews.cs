using Calculations.Domain.CarBonus;

namespace Calculations.Api.Persistence.Views;

// Keyless, read-only entities over the hr.*_list views (same views as the Quarkus backend reads).

/// <summary>hr.car_status_periods - periods from changes (LEAD): input of the calculation.</summary>
public sealed class CarStatusPeriodView
{
    public int EmployeeId { get; init; }
    public CarCode CarCode { get; init; }
    public string? PlateNo { get; init; }
    public DateOnly ValidFrom { get; init; }
    public DateOnly? ValidTo { get; init; }
}

/// <summary>hr.employees_list</summary>
public sealed class EmployeeListView
{
    public int Id { get; init; }
    public required string FullName { get; init; }
    public int AssignmentCount { get; init; }
    public int ActiveAssignmentCount { get; init; }
}

/// <summary>hr.projects_list</summary>
public sealed class ProjectListView
{
    public required string Code { get; init; }
    public required string Name { get; init; }
    public DateTime CreatedAt { get; init; }
    public required string CreatedBy { get; init; }
    public int EmployeeCount { get; init; }
    public int ActiveEmployeeCount { get; init; }
}

/// <summary>hr.assignments_list</summary>
public sealed class AssignmentListView
{
    public int Id { get; init; }
    public int EmployeeId { get; init; }
    public required string FullName { get; init; }
    public required string ProjectCode { get; init; }
    public required string ProjectName { get; init; }
    public DateOnly StartDate { get; init; }
    public DateOnly? EndDate { get; init; }
}

/// <summary>hr.car_bonus_month_list</summary>
public sealed class CarBonusMonthListView
{
    public DateOnly MonthStart { get; init; }
    public int EmployeeId { get; init; }
    public required string FullName { get; init; }
    public short ProjectDays { get; init; }
    public short OwnCarDays { get; init; }
    public short CompanyCarDays { get; init; }
    public short NoCarDays { get; init; }
    public decimal BonusEur { get; init; }
    public decimal DeductionEur { get; init; }
    public decimal TotalEur { get; init; }
    public DateTime CalculatedAt { get; init; }
    public required string CalculatedBy { get; init; }
    public bool IsClosed { get; init; }
}

/// <summary>hr.car_bonus_day_list</summary>
public sealed class CarBonusDayListView
{
    public DateOnly MonthStart { get; init; }
    public int EmployeeId { get; init; }
    public DateOnly DayDate { get; init; }
    public bool IsWorkingDay { get; init; }
    public string? HolidayName { get; init; }
    public CarCode CarCode { get; init; }
    public decimal AmountEur { get; init; }
}

/// <summary>hr.payroll_month_list</summary>
public sealed class PayrollMonthListView
{
    public DateOnly MonthStart { get; init; }
    public DateTime? ClosedAt { get; init; }
    public string? ClosedBy { get; init; }
    public bool IsClosed { get; init; }
    public long EmployeeCount { get; init; }
    public decimal TotalEur { get; init; }
}

/// <summary>hr.payroll_month_log_list</summary>
public sealed class PayrollMonthLogListView
{
    public int Id { get; init; }
    public DateOnly MonthStart { get; init; }
    public required string ActionCode { get; init; }
    public DateTime ActedAt { get; init; }
    public required string ActedBy { get; init; }
    public string? Detail { get; init; }
}
