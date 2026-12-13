namespace Calculations.Domain.CarBonus;

/// <summary>Employee car status; text COMPANY_CAR / OWN_CAR / NONE in the API and the database (<see cref="CarCodes"/>).</summary>
public enum CarCode
{
    CompanyCar,
    OwnCar,
    None,
}

/// <summary>Code text in the API, the database (hr.car_status_changes.car_code) and messages - same as the Quarkus backend.</summary>
public static class CarCodes
{
    extension(CarCode code)
    {
        public string ToCode() =>
            code switch
            {
                CarCode.CompanyCar => "COMPANY_CAR",
                CarCode.OwnCar => "OWN_CAR",
                CarCode.None => "NONE",
                _ => throw new ArgumentOutOfRangeException(nameof(code), code, null),
            };
    }

    public static bool TryParse(string? text, out CarCode code)
    {
        switch (text)
        {
            case "COMPANY_CAR":
                code = CarCode.CompanyCar;
                return true;
            case "OWN_CAR":
                code = CarCode.OwnCar;
                return true;
            case "NONE":
                code = CarCode.None;
                return true;
            default:
                code = default;
                return false;
        }
    }

    public static CarCode Parse(string text) =>
        TryParse(text, out var code) ? code : throw new ArgumentException($"Unknown car code '{text}'", nameof(text));
}

/// <summary>A day from dbo.calendar.</summary>
public sealed record CalendarDay(DateOnly Date, bool IsWorkingDay);

/// <summary>Project assignment (hr.assignments); dates inclusive, <see cref="EndDate"/> null = open-ended.</summary>
public sealed record Assignment
{
    public Assignment(int employeeId, string projectCode, DateOnly startDate, DateOnly? endDate)
    {
        if (endDate is { } end && end < startDate)
            throw new ArgumentException($"Assignment ends ({end.Iso()}) before it starts ({startDate.Iso()})", nameof(endDate));
        EmployeeId = employeeId;
        ProjectCode = projectCode;
        StartDate = startDate;
        EndDate = endDate;
    }

    public int EmployeeId { get; }

    public string ProjectCode { get; }

    public DateOnly StartDate { get; }

    public DateOnly? EndDate { get; }

    public bool Covers(DateOnly day) => day >= StartDate && (EndDate is null || day <= EndDate);
}

/// <summary>Car status change "from a day", with no end date (hr.car_status_changes).</summary>
public sealed record CarStatusChange(int EmployeeId, DateOnly EffectiveFrom, CarCode CarCode, string? PlateNo);

/// <summary>Car status period (view hr.car_status_periods); dates inclusive, <see cref="ValidTo"/> null = open-ended.</summary>
public sealed record CarStatusPeriod(int EmployeeId, CarCode CarCode, string? PlateNo, DateOnly ValidFrom, DateOnly? ValidTo)
{
    public bool Covers(DateOnly day) => day >= ValidFrom && (ValidTo is null || day <= ValidTo);

    /// <summary>Same as the hr.car_status_periods view (LEAD): the end is the day before the employee's next change.</summary>
    public static IReadOnlyList<CarStatusPeriod> FromChanges(IEnumerable<CarStatusChange> changes) =>
        [
            .. changes
                .GroupBy(c => c.EmployeeId)
                .OrderBy(g => g.Key)
                .SelectMany(g =>
                {
                    var sorted = g.OrderBy(c => c.EffectiveFrom).ToList();
                    return sorted.Select(
                        (change, i) =>
                            new CarStatusPeriod(
                                change.EmployeeId,
                                change.CarCode,
                                change.PlateNo,
                                change.EffectiveFrom,
                                i + 1 < sorted.Count ? sorted[i + 1].EffectiveFrom.AddDays(-1) : null
                            )
                    );
                }),
        ];
}

/// <summary>Rate with a validity period (hr.car_rates); positive = bonus, negative = deduction.</summary>
public sealed record CarRate
{
    public CarRate(CarCode rateCode, DateOnly validFrom, DateOnly? validTo, decimal amountEur)
    {
        if (rateCode == CarCode.None)
            throw new ArgumentException("NONE has no rate, it is always 0", nameof(rateCode));
        if (validTo is { } to && to < validFrom)
            throw new ArgumentException(
                $"Rate {rateCode.ToCode()} ends ({to.Iso()}) before it starts ({validFrom.Iso()})",
                nameof(validTo)
            );
        if (amountEur.Scale > Money.Scale)
            throw new ArgumentException($"Rate amount {amountEur} has more than {Money.Scale} decimal places", nameof(amountEur));
        RateCode = rateCode;
        ValidFrom = validFrom;
        ValidTo = validTo;
        AmountEur = amountEur;
    }

    public CarCode RateCode { get; }

    public DateOnly ValidFrom { get; }

    public DateOnly? ValidTo { get; }

    public decimal AmountEur { get; }

    public bool Covers(DateOnly day) => day >= ValidFrom && (ValidTo is null || day <= ValidTo);
}

/// <summary>Everything one month's calculation needs. The application loads it from the database (possibly for one employee only).</summary>
public sealed record CarBonusInput(
    YearMonth Month,
    IReadOnlyList<CalendarDay> Calendar,
    IReadOnlyList<Assignment> Assignments,
    IReadOnlyList<CarStatusPeriod> CarStatusPeriods,
    IReadOnlyList<CarRate> Rates,
    bool WorkingDaysOnly = true
);

/// <summary>Step 1: the employee was on a project that day.</summary>
public sealed record ProjectDay(int EmployeeId, DateOnly Date);

/// <summary>Step 2: car status on a project day.</summary>
public sealed record CarDay(int EmployeeId, DateOnly Date, CarCode CarCode);

/// <summary>Step 3: the day's amount; <see cref="AmountEur"/> null = no rate (the preview shows it, the calculation refuses).</summary>
public sealed record CarBonusDay(int EmployeeId, DateOnly Date, CarCode CarCode, decimal? AmountEur);

/// <summary>A calculated day, saved to hr.car_bonus_day.</summary>
public sealed record CarBonusDayAmount(DateOnly Date, CarCode CarCode, decimal AmountEur);

/// <summary>An employee's month result (hr.car_bonus_month) with the days it was made of.</summary>
public sealed record CarBonusMonth(
    YearMonth Month,
    int EmployeeId,
    int ProjectDays,
    int OwnCarDays,
    int CompanyCarDays,
    int NoCarDays,
    decimal BonusEur,
    decimal DeductionEur,
    decimal TotalEur,
    IReadOnlyList<CarBonusDayAmount> Days
)
{
    // a record compares lists by reference - compare the result by the days' content
    public bool Equals(CarBonusMonth? other) =>
        other is not null
        && (Month, EmployeeId, ProjectDays, OwnCarDays, CompanyCarDays, NoCarDays, BonusEur, DeductionEur, TotalEur)
            == (
                other.Month,
                other.EmployeeId,
                other.ProjectDays,
                other.OwnCarDays,
                other.CompanyCarDays,
                other.NoCarDays,
                other.BonusEur,
                other.DeductionEur,
                other.TotalEur
            )
        && Days.SequenceEqual(other.Days);

    public override int GetHashCode() => HashCode.Combine(Month, EmployeeId, TotalEur, Days.Count);
}

/// <summary>Month result: one row per employee with at least one project day.</summary>
public sealed record CarBonusResult(YearMonth Month, IReadOnlyList<CarBonusMonth> Employees)
{
    public decimal TotalEur => Employees.Aggregate(Money.Zero, (acc, e) => acc + e.TotalEur);

    public bool Equals(CarBonusResult? other) => other is not null && Month == other.Month && Employees.SequenceEqual(other.Employees);

    public override int GetHashCode() => HashCode.Combine(Month, Employees.Count);
}

/// <summary>EUR amounts with two decimal places (decimal(9,2) in the database).</summary>
public static class Money
{
    public const int Scale = 2;

    /// <summary>0.00 - decimal keeps its scale, so "0.00" rather than "0" in JSON and text comparisons.</summary>
    public static readonly decimal Zero = 0.00m;

    extension(decimal amount)
    {
        /// <summary>Scale exactly 2 (5 → 5.00); more decimal places is bad data, not something to round.</summary>
        public decimal ToMoney()
        {
            var rounded = decimal.Round(amount, Scale);
            if (rounded != amount)
                throw new ArgumentException($"Amount {amount} has more than {Scale} decimal places", nameof(amount));
            return rounded + Zero;
        }
    }
}
