using Calculations.Domain.CarBonus;

namespace Calculations.Api.Persistence.Entities;

/// <summary>dbo.calendar - one row per day, working days and Polish public holidays.</summary>
public sealed class CalendarDayEntity
{
    public DateOnly DayDate { get; init; }
    public bool IsWorkingDay { get; init; }
    public string? HolidayName { get; init; }
}

/// <summary>hr.car_status_changes - car status "from a day"; periods come from the hr.car_status_periods view.</summary>
public sealed class CarStatusChangeEntity
{
    public int EmployeeId { get; init; }
    public DateOnly EffectiveFrom { get; init; }
    public CarCode CarCode { get; set; }
    public string? PlateNo { get; set; }
    public DateTime RecordedAt { get; set; }
    public required string RecordedBy { get; set; }
}

/// <summary>hr.car_rates - positive = bonus, negative = deduction; RateCode is OWN_CAR or COMPANY_CAR.</summary>
public sealed class CarRateEntity
{
    public CarCode RateCode { get; init; }
    public DateOnly ValidFrom { get; init; }
    public DateOnly? ValidTo { get; init; }
    public decimal AmountEur { get; init; }
}

/// <summary>hr.car_bonus_month - an employee's result for a month; replaced as a whole by every calculation.</summary>
public sealed class CarBonusMonthEntity
{
    public DateOnly MonthStart { get; init; }
    public int EmployeeId { get; init; }
    public short ProjectDays { get; init; }
    public short OwnCarDays { get; init; }
    public short CompanyCarDays { get; init; }
    public short NoCarDays { get; init; }
    public decimal BonusEur { get; init; }
    public decimal DeductionEur { get; init; }
    public decimal TotalEur { get; init; }
    public DateTime CalculatedAt { get; init; }
    public required string CalculatedBy { get; init; }
}

/// <summary>hr.car_bonus_day - the days a month result was made of; deleted with it (ON DELETE CASCADE).</summary>
public sealed class CarBonusDayEntity
{
    public DateOnly MonthStart { get; init; }
    public int EmployeeId { get; init; }
    public DateOnly DayDate { get; init; }
    public CarCode CarCode { get; init; }
    public decimal AmountEur { get; init; }
}
