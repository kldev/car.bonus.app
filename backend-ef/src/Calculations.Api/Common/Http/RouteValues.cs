using System.Globalization;
using Calculations.Domain;

namespace Calculations.Api.Common.Http;

/// <summary>Values from the path or a body, parsed with the same messages as the Quarkus backend (Params.kt).</summary>
public static class RouteValues
{
    /// <summary>{month} = "2026-11" or any day of the month, "2026-11-15".</summary>
    public static Result<YearMonth> Month(string text) =>
        YearMonth.TryParse(text, out var month)
            ? month
            : Fail.Invalid(new Problem("month.invalid", "#/month", $"Miesiąc w formacie RRRR-MM, np. 2026-11 (jest: {text})."));

    /// <summary>A day as "2026-11-16"; <paramref name="field"/> - the JSON pointer of the field in the problem.</summary>
    public static Result<DateOnly> Date(string text, string field) =>
        DateOnly.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date
            : Fail.Invalid(new Problem("date.invalid", field, $"Data w formacie RRRR-MM-DD (jest: {text})."));
}
