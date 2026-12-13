namespace Calculations.Api.Persistence.Entities;

/// <summary>hr.payroll_month - created by the first calculation; its row is the lock every write takes (UPDLOCK, HOLDLOCK).</summary>
public sealed class PayrollMonthEntity
{
    public DateOnly MonthStart { get; init; }
    public DateTime? ClosedAt { get; set; }
    public string? ClosedBy { get; set; }
}

/// <summary>hr.payroll_month_log - history of a month: calculated, closed, reopened.</summary>
public sealed class PayrollMonthLogEntity
{
    public int Id { get; init; }
    public DateOnly MonthStart { get; init; }
    public required string ActionCode { get; init; }
    public DateTime ActedAt { get; init; }
    public required string ActedBy { get; init; }
    public string? Detail { get; init; }
}
