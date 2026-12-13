using System.Globalization;
using System.Text;
using Calculations.Domain.CarBonus;
using static Calculations.Domain.Tests.CarBonus.FleetData;

namespace Calculations.Domain.Tests.CarBonus;

/// <summary>December 2026 for <see cref="FleetData"/>; expected values worked out by hand (days and rates described in FleetData).</summary>
public sealed class FleetCalculationTests(ITestOutputHelper output)
{
    private readonly CarBonusResult _result = CarBonusCalculator.Calculate(Input()).Ok();

    private sealed record Expected(int EmployeeId, int Days, int Own, int Company, int None, string Bonus, string Deduction, string Total);

    [Fact]
    public void December_result_of_every_employee()
    {
        Expected[] expected =
        [
            new(Ewa, 21, 0, 21, 0, "0.00", "73.00", "-73.00"), // 11 x -3 + 10 x -4
            new(Filip, 21, 21, 0, 0, "126.00", "0.00", "126.00"), // 21 x 6, two projects counted once
            new(Gosia, 10, 0, 10, 0, "0.00", "33.00", "-33.00"), // 7-11, 14-15: 7 x -3; 16-18: 3 x -4
            new(Henryk, 21, 0, 8, 13, "0.00", "24.00", "-24.00"), // 1-4, 7-10: 8 x -3; no car from Dec 11
            new(Igor, 21, 8, 13, 0, "48.00", "49.00", "-1.00"), // 8 x 6; 11, 14, 15: 3 x -3; from Dec 16: 10 x -4
            new(Julia, 12, 0, 12, 0, "0.00", "46.00", "-46.00"), // 14-15: 2 x -3; from Dec 16: 10 x -4
            new(Kamil, 4, 0, 4, 0, "0.00", "12.00", "-12.00"), // Dec 1-4: 4 x -3
            new(Lena, 21, 0, 0, 21, "0.00", "0.00", "0.00"), // no car: zeros, but the row exists
        ];

        var actual = _result.Employees.Select(e => new Expected(
            e.EmployeeId,
            e.ProjectDays,
            e.OwnCarDays,
            e.CompanyCarDays,
            e.NoCarDays,
            Text(e.BonusEur),
            Text(e.DeductionEur),
            Text(e.TotalEur)
        ));

        output.WriteLine(Report());
        Assert.Equal(expected, actual);
    }

    [Fact]
    public void Marek_only_holidays_and_weekend_and_Natalia_from_January_have_no_row() =>
        Assert.Equal(Enumerable.Range(Ewa, Lena), _result.Employees.Select(e => e.EmployeeId));

    [Fact]
    public void Month_total_and_day_count()
    {
        Assert.Equal("-63.00", Text(_result.TotalEur));
        Assert.Equal(131, _result.Employees.Sum(e => e.Days.Count));
        foreach (var e in _result.Employees)
            Assert.Equal(e.TotalEur, e.Days.Sum(d => d.AmountEur));
    }

    [Fact]
    public void All_days_Marek_has_4_days_without_a_car_December_24_to_27()
    {
        var marek = CarBonusCalculator.Calculate(Input(workingDaysOnly: false)).Ok().Employees.Single(e => e.EmployeeId == Marek);
        Assert.Equal(4, marek.NoCarDays);
        Assert.Equal("0.00", Text(marek.TotalEur));
    }

    [Fact]
    public void Company_car_rate_change_mid_month_Igor_on_December_15_and_16()
    {
        var igor = _result.Employees.Single(e => e.EmployeeId == Igor).Days.ToDictionary(d => d.Date.Day);
        Assert.Equal("6.00", Text(igor[10].AmountEur)); // last day with own car
        Assert.Equal("-3.00", Text(igor[15].AmountEur));
        Assert.Equal("-4.00", Text(igor[16].AmountEur));
    }

    private string Report()
    {
        var text = new StringBuilder();
        text.AppendLine(CultureInfo.InvariantCulture, $"December 2026 - {_result.Employees.Count} employees with a result");
        text.AppendLine(
            CultureInfo.InvariantCulture,
            $"{"id", -3} {"name", -8} {"days", 5} {"own", 5} {"comp.", 5} {"none", 5} {"bonus", 8} {"deduct.", 8} {"total", 8}"
        );
        foreach (var e in _result.Employees)
        {
            text.AppendLine(
                CultureInfo.InvariantCulture,
                $"{e.EmployeeId, -3} {Names[e.EmployeeId], -8} {e.ProjectDays, 5} {e.OwnCarDays, 5} {e.CompanyCarDays, 5} {e.NoCarDays, 5} {Text(e.BonusEur), 8} {Text(e.DeductionEur), 8} {Text(e.TotalEur), 8}"
            );
        }
        text.Append(CultureInfo.InvariantCulture, $"TOTAL {Text(_result.TotalEur), 55}");
        return text.ToString();
    }

    private static string Text(decimal amount) => amount.ToString(CultureInfo.InvariantCulture);
}
