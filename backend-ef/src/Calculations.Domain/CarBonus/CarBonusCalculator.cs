namespace Calculations.Domain.CarBonus;

/// <summary>
/// Car bonus / deduction for one month. Periods (assignments, car statuses, rates) are expanded into days
/// and every rule is applied to a single day - three steps, each testable on its own:
/// <list type="number">
/// <item><see cref="ProjectDays"/> - project days: a day covered by an assignment (end_date null = open-ended); with workingDaysOnly
/// only working days from the calendar; several assignments on the same day = one day.</item>
/// <item><see cref="CarDays"/> - car status that day from the periods; a day before the first change = NONE.</item>
/// <item><see cref="BonusDays"/> - the amount from the rate valid on THAT day; NONE = 0; no rate = null (not zero).</item>
/// </list>
/// <see cref="Calculate"/> combines the steps, refuses when the calendar or a rate is missing and sums each employee's result.
/// Refusals are returned as <see cref="Failure"/>, not thrown. Saves nothing - saving, locking and closing the month belong to the application layer.
/// </summary>
public static class CarBonusCalculator
{
    public static IReadOnlyList<ProjectDay> ProjectDays(
        YearMonth month,
        IEnumerable<CalendarDay> calendar,
        IEnumerable<Assignment> assignments,
        bool workingDaysOnly
    )
    {
        var days = calendar
            .Where(c => YearMonth.From(c.Date) == month && (!workingDaysOnly || c.IsWorkingDay))
            .Select(c => c.Date)
            .Distinct()
            .Order()
            .ToList();

        return
        [
            .. assignments
                .GroupBy(a => a.EmployeeId)
                .OrderBy(g => g.Key)
                .SelectMany(g => days.Where(day => g.Any(a => a.Covers(day))).Select(day => new ProjectDay(g.Key, day))),
        ];
    }

    public static IReadOnlyList<CarDay> CarDays(IEnumerable<ProjectDay> projectDays, IEnumerable<CarStatusPeriod> periods)
    {
        var byEmployee = periods.ToLookup(p => p.EmployeeId);
        return
        [
            .. projectDays.Select(day =>
            {
                var matching = byEmployee[day.EmployeeId].Where(p => p.Covers(day.Date)).ToList();
                // periods from the view (LEAD) cannot overlap: one change per employee and day
                if (matching.Count > 1)
                    throw new InvalidOperationException(
                        $"Overlapping car status periods for employee {day.EmployeeId} on {day.Date.Iso()}"
                    );
                return new CarDay(day.EmployeeId, day.Date, matching.SingleOrDefault()?.CarCode ?? CarCode.None);
            }),
        ];
    }

    /// <summary>Two rates of the same code on one day fail with <see cref="MissingConfiguration"/>: a configuration error, not a pick of the first one.</summary>
    public static Result<IReadOnlyList<CarBonusDay>> BonusDays(IEnumerable<CarDay> carDays, IEnumerable<CarRate> rates)
    {
        var byCode = rates.ToLookup(r => r.RateCode);
        var days = new List<CarBonusDay>();
        foreach (var day in carDays)
        {
            decimal? amount = Money.Zero;
            if (day.CarCode != CarCode.None)
            {
                var matching = byCode[day.CarCode].Where(r => r.Covers(day.Date)).ToList();
                if (matching.Count > 1)
                {
                    return Fail.MissingConfiguration(
                        new Problem("car_bonus.rate_ambiguous", null, $"Kilka stawek {day.CarCode.ToCode()} na dzień {day.Date.Iso()}.")
                    );
                }
                amount = matching.SingleOrDefault()?.AmountEur.ToMoney();
            }
            days.Add(new CarBonusDay(day.EmployeeId, day.Date, day.CarCode, amount));
        }
        return days;
    }

    /// <summary>Day-by-day preview without saving and without refusing a missing rate (AmountEur null) - the answer to "why this amount".</summary>
    public static Result<IReadOnlyList<CarBonusDay>> Preview(CarBonusInput input)
    {
        var projectDays = ProjectDays(input.Month, input.Calendar, input.Assignments, input.WorkingDaysOnly);
        return BonusDays(CarDays(projectDays, input.CarStatusPeriods), input.Rates);
    }

    public static Result<CarBonusResult> Calculate(CarBonusInput input) =>
        EnsureCalendarCoversMonth(input.Month, input.Calendar).Then(_ => Preview(input)).Then(days => Sum(input.Month, days));

    private static Result<CarBonusResult> Sum(YearMonth month, IReadOnlyList<CarBonusDay> days)
    {
        var missing = days.Where(d => d.AmountEur is null).ToList();
        if (missing.Count > 0)
        {
            return Fail.MissingConfiguration([
                .. missing
                    .GroupBy(d => d.CarCode)
                    .Select(g => new Problem(
                        "car_bonus.rate_missing",
                        null,
                        $"Brak stawki {g.Key.ToCode()} na dzień {g.Min(d => d.Date).Iso()}."
                    )),
            ]);
        }

        var employees = days.GroupBy(d => d.EmployeeId)
            .OrderBy(g => g.Key)
            .Select(g => Summarize(month, g.Key, [.. g.OrderBy(d => d.Date)]))
            .ToList();
        return new CarBonusResult(month, employees);
    }

    private static CarBonusMonth Summarize(YearMonth month, int employeeId, IReadOnlyList<CarBonusDay> days)
    {
        var amounts = days.Select(d => new CarBonusDayAmount(
                d.Date,
                d.CarCode,
                d.AmountEur ?? throw new InvalidOperationException("missing rate checked above")
            ))
            .ToList();
        var bonus = amounts.Where(d => d.AmountEur > 0).Aggregate(Money.Zero, (acc, d) => acc + d.AmountEur);
        var deduction = amounts.Where(d => d.AmountEur < 0).Aggregate(Money.Zero, (acc, d) => acc - d.AmountEur);
        return new CarBonusMonth(
            Month: month,
            EmployeeId: employeeId,
            ProjectDays: amounts.Count,
            OwnCarDays: amounts.Count(d => d.CarCode == CarCode.OwnCar),
            CompanyCarDays: amounts.Count(d => d.CarCode == CarCode.CompanyCar),
            NoCarDays: amounts.Count(d => d.CarCode == CarCode.None),
            BonusEur: bonus,
            DeductionEur: deduction,
            TotalEur: bonus - deduction,
            Days: amounts
        );
    }

    private static Result<Done> EnsureCalendarCoversMonth(YearMonth month, IEnumerable<CalendarDay> calendar)
    {
        var known = calendar.Select(c => c.Date).ToHashSet();
        for (var day = month.FirstDay; day <= month.LastDay; day = day.AddDays(1))
        {
            if (!known.Contains(day))
            {
                return Fail.MissingConfiguration(
                    new Problem("car_bonus.calendar_missing", null, $"Brak dnia {day.Iso()} w kalendarzu - uzupełnij dbo.calendar.")
                );
            }
        }
        return Done.Value;
    }
}
