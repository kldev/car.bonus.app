using System.Globalization;
using Calculations.Domain.CarBonus;

namespace Calculations.Domain.Tests.CarBonus;

/// <summary>Test data from the article (same as the demo data in the database). Anna = 1, Bartek = 2, Celina = 3, Darek = 4.</summary>
internal static class ArticleData
{
    public const int Anna = 1;
    public const int Bartek = 2;
    public const int Celina = 3;
    public const int Darek = 4;

    public static readonly YearMonth November = new(2026, 11);
    public static readonly YearMonth December = new(2026, 12);

    private static readonly HashSet<DateOnly> Holidays =
    [
        D("2026-11-01"),
        D("2026-11-11"),
        D("2026-12-24"),
        D("2026-12-25"),
        D("2026-12-26"),
    ];

    /// <summary>Mon-Fri working days except holidays; like dbo.calendar for autumn 2026.</summary>
    public static readonly IReadOnlyList<CalendarDay> Calendar = Days(D("2026-09-01"), D("2026-12-31"), Holidays);

    public static readonly IReadOnlyList<Assignment> Assignments =
    [
        new(Anna, "PRJ-A", D("2026-10-01"), null),
        new(Bartek, "PRJ-B", D("2026-11-01"), D("2026-11-20")),
        new(Bartek, "PRJ-C", D("2026-11-10"), null),
        new(Celina, "PRJ-B", D("2026-11-09"), D("2026-11-13")),
        new(Darek, "PRJ-A", D("2026-09-01"), D("2026-10-31")),
    ];

    public static readonly IReadOnlyList<CarStatusChange> CarChanges =
    [
        new(Anna, D("2026-01-01"), CarCode.OwnCar, "WX 11111"),
        new(Bartek, D("2026-01-01"), CarCode.OwnCar, "KR 22222"),
        new(Bartek, D("2026-11-16"), CarCode.CompanyCar, "WE 900AA"),
        new(Darek, D("2026-01-01"), CarCode.OwnCar, "GD 44444"),
    ];

    public static readonly IReadOnlyList<CarRate> Rates =
    [
        new(CarCode.OwnCar, D("2026-01-01"), D("2026-11-30"), 5.00m),
        new(CarCode.OwnCar, D("2026-12-01"), null, 6.00m),
        new(CarCode.CompanyCar, D("2026-01-01"), null, -3.00m),
    ];

    public static CarBonusInput Input(
        YearMonth month,
        IEnumerable<CarStatusChange>? changes = null,
        IReadOnlyList<CarRate>? rates = null,
        IReadOnlyList<Assignment>? assignments = null,
        IReadOnlyList<CalendarDay>? calendar = null,
        bool workingDaysOnly = true
    ) =>
        new(
            month,
            calendar ?? Calendar,
            assignments ?? Assignments,
            CarStatusPeriod.FromChanges(changes ?? CarChanges),
            rates ?? Rates,
            workingDaysOnly
        );

    public static DateOnly D(string text) => DateOnly.ParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture);

    /// <summary>Calendar from-to: Mon-Fri working days except holidays.</summary>
    public static IReadOnlyList<CalendarDay> Days(DateOnly from, DateOnly to, IReadOnlySet<DateOnly> holidays)
    {
        var days = new List<CalendarDay>();
        for (var day = from; day <= to; day = day.AddDays(1))
            days.Add(new CalendarDay(day, day.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday) && !holidays.Contains(day)));
        return days;
    }
}
