using System.Globalization;

namespace Calculations.Domain;

/// <summary>Payroll month (like java.time.YearMonth); "2026-11" as text, the first day of the month in the database.</summary>
public readonly record struct YearMonth(int Year, int Month) : IComparable<YearMonth>
{
    public static YearMonth From(DateOnly date) => new(date.Year, date.Month);

    /// <summary>"2026-11" or any day of the month, "2026-11-16" (as in API paths).</summary>
    public static bool TryParse(string? text, out YearMonth month)
    {
        month = default;
        if (text is null)
            return false;
        if (
            DateOnly.TryParseExact(text, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out var first)
            || DateOnly.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out first)
        )
        {
            month = From(first);
            return true;
        }
        return false;
    }

    public DateOnly FirstDay => new(Year, Month, 1);

    public DateOnly LastDay => new(Year, Month, DateTime.DaysInMonth(Year, Month));

    public YearMonth Next => From(FirstDay.AddMonths(1));

    public int CompareTo(YearMonth other) => (Year, Month).CompareTo((other.Year, other.Month));

    public static bool operator <(YearMonth left, YearMonth right) => left.CompareTo(right) < 0;

    public static bool operator >(YearMonth left, YearMonth right) => left.CompareTo(right) > 0;

    public static bool operator <=(YearMonth left, YearMonth right) => left.CompareTo(right) <= 0;

    public static bool operator >=(YearMonth left, YearMonth right) => left.CompareTo(right) >= 0;

    public override string ToString() => $"{Year:D4}-{Month:D2}";
}

/// <summary>Dates in messages always as in the API ("2026-11-23"), whatever the culture.</summary>
public static class DateText
{
    extension(DateOnly date)
    {
        public string Iso() => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        /// <summary>Any day of a month → the month (like DATEFROMPARTS(YEAR, MONTH, 1) in the procedure).</summary>
        public YearMonth PayrollMonth() => YearMonth.From(date);
    }
}
