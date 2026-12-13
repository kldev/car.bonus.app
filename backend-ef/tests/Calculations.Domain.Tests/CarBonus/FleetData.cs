using Calculations.Domain.CarBonus;
using static Calculations.Domain.Tests.CarBonus.ArticleData;

namespace Calculations.Domain.Tests.CarBonus;

/// <summary>
/// Second data set: 10 employees, 5 projects, 5 company cars, 2 private cars, December 2026.
/// December 2026: 21 working days (23 Mon-Fri minus Dec 24 and 25; Dec 26 is a Saturday).
///   up to Dec 15: 1-4, 7-11, 14-15 = 11 days; from Dec 16: 16-18, 21-23, 28-31 = 10 days.
/// Rates: own car 6.00 (from Dec 1), company car -3.00 until Dec 15 and -4.00 from Dec 16 (rate change mid-month).
/// Company cars: WE 101AA (Ewa), WE 102AA (Gosia), WE 103AA (Henryk until Dec 10, then Igor),
/// WE 104AA (Julia from Dec 14), WE 105AA (Kamil until Dec 4, Natalia from 2027-01-04).
/// Private cars: KR 55501 (Filip), GD 55502 (Igor until Dec 10).
/// </summary>
internal static class FleetData
{
    public const int Ewa = 1;
    public const int Filip = 2;
    public const int Gosia = 3;
    public const int Henryk = 4;
    public const int Igor = 5;
    public const int Julia = 6;
    public const int Kamil = 7;
    public const int Lena = 8;
    public const int Marek = 9;
    private const int Natalia = 10;

    public static readonly IReadOnlyDictionary<int, string> Names = new Dictionary<int, string>
    {
        [Ewa] = "Ewa",
        [Filip] = "Filip",
        [Gosia] = "Gosia",
        [Henryk] = "Henryk",
        [Igor] = "Igor",
        [Julia] = "Julia",
        [Kamil] = "Kamil",
        [Lena] = "Lena",
        [Marek] = "Marek",
        [Natalia] = "Natalia",
    };

    private static readonly HashSet<DateOnly> Holidays =
    [
        D("2026-11-01"),
        D("2026-11-11"),
        D("2026-12-24"),
        D("2026-12-25"),
        D("2026-12-26"),
        D("2027-01-01"),
        D("2027-01-06"),
    ];

    private static readonly IReadOnlyList<CalendarDay> Calendar = Days(D("2026-11-01"), D("2027-01-31"), Holidays);

    private static readonly IReadOnlyList<Assignment> Assignments =
    [
        new(Ewa, "PRJ-1", D("2026-11-01"), null), // all of December
        new(Filip, "PRJ-1", D("2026-12-01"), D("2026-12-18")), // two projects at once from Dec 10 = all of December, counted once
        new(Filip, "PRJ-2", D("2026-12-10"), null),
        new(Gosia, "PRJ-2", D("2026-12-07"), D("2026-12-18")), // 2 weeks = 10 days
        new(Henryk, "PRJ-3", D("2026-10-01"), null),
        new(Igor, "PRJ-3", D("2026-10-01"), null),
        new(Julia, "PRJ-4", D("2026-12-14"), null), // joins mid-month
        new(Kamil, "PRJ-4", D("2026-11-01"), D("2026-12-04")), // ends Dec 4
        new(Lena, "PRJ-5", D("2026-09-01"), null), // no car
        new(Marek, "PRJ-5", D("2026-12-24"), D("2026-12-27")), // only holidays and a weekend = 0 working days
        new(Natalia, "PRJ-5", D("2027-01-04"), null), // starts in January
    ];

    private static readonly IReadOnlyList<CarStatusChange> CarChanges =
    [
        new(Ewa, D("2026-11-01"), CarCode.CompanyCar, "WE 101AA"),
        new(Filip, D("2026-01-01"), CarCode.OwnCar, "KR 55501"),
        new(Gosia, D("2026-12-01"), CarCode.CompanyCar, "WE 102AA"),
        new(Henryk, D("2026-06-01"), CarCode.CompanyCar, "WE 103AA"),
        new(Henryk, D("2026-12-11"), CarCode.None, null), // hands the car over to Igor
        new(Igor, D("2026-03-01"), CarCode.OwnCar, "GD 55502"),
        new(Igor, D("2026-12-11"), CarCode.CompanyCar, "WE 103AA"), // takes over Henryk's car
        new(Julia, D("2026-12-14"), CarCode.CompanyCar, "WE 104AA"),
        new(Kamil, D("2026-06-01"), CarCode.CompanyCar, "WE 105AA"),
        new(Kamil, D("2026-12-05"), CarCode.None, null),
        new(Natalia, D("2027-01-04"), CarCode.CompanyCar, "WE 105AA"),
    ];

    private static readonly IReadOnlyList<CarRate> Rates =
    [
        new(CarCode.OwnCar, D("2026-01-01"), D("2026-11-30"), 5.00m),
        new(CarCode.OwnCar, D("2026-12-01"), null, 6.00m),
        new(CarCode.CompanyCar, D("2026-01-01"), D("2026-12-15"), -3.00m),
        new(CarCode.CompanyCar, D("2026-12-16"), null, -4.00m),
    ];

    public static CarBonusInput Input(bool workingDaysOnly = true) =>
        new(December, Calendar, Assignments, CarStatusPeriod.FromChanges(CarChanges), Rates, workingDaysOnly);
}
