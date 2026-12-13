using Calculations.Domain;

namespace Calculations.Api.Common.Http;

/// <summary>Values from the path, parsed with the same messages as the Quarkus backend (Params.kt).</summary>
public static class RouteValues
{
    /// <summary>{month} = "2026-11" or any day of the month, "2026-11-15".</summary>
    public static Result<YearMonth> Month(string text) =>
        YearMonth.TryParse(text, out var month)
            ? month
            : Fail.Invalid(new Problem("month.invalid", "#/month", $"Miesiąc w formacie RRRR-MM, np. 2026-11 (jest: {text})."));
}
