using Calculations.Domain.CarBonus;
using static Calculations.Domain.Tests.CarBonus.ArticleData;

namespace Calculations.Domain.Tests.CarBonus;

/// <summary>Expected values worked out by hand from the calendar (the article, sections 5 and 6). November 2026: 20 working days.</summary>
public static class CarBonusCalculatorTests
{
    public sealed class Step1ProjectDays
    {
        private static int Count(int employeeId, bool workingDaysOnly) =>
            CarBonusCalculator.ProjectDays(November, Calendar, Assignments, workingDaysOnly).Count(d => d.EmployeeId == employeeId);

        [Fact]
        public void Two_assignments_at_once_give_one_day_Bartek_has_20_working_days_not_29() => Assert.Equal(20, Count(Bartek, true));

        [Fact]
        public void Without_the_working_day_filter_Bartek_has_all_of_November() => Assert.Equal(30, Count(Bartek, false));

        [Fact]
        public void Celina_November_9_to_13_without_the_November_11_holiday_is_4_days() => Assert.Equal(4, Count(Celina, true));

        [Fact]
        public void Darek_ended_in_October_no_days() => Assert.Equal(0, Count(Darek, true));
    }

    public sealed class Step2CarStatus
    {
        [Fact]
        public void Anna_in_December_returning_the_car_on_the_7th_and_back_on_the_14th_has_16_days_with_a_car_and_5_without()
        {
            var changes = CarChanges.Concat([
                new CarStatusChange(Anna, D("2026-12-07"), CarCode.None, null),
                new CarStatusChange(Anna, D("2026-12-14"), CarCode.OwnCar, "WX 11111"),
            ]);
            var input = Input(December, changes);
            var projectDays = CarBonusCalculator
                .ProjectDays(December, input.Calendar, input.Assignments, true)
                .Where(d => d.EmployeeId == Anna);

            var counts = CarBonusCalculator
                .CarDays(projectDays, input.CarStatusPeriods)
                .GroupBy(d => d.CarCode)
                .ToDictionary(g => g.Key, g => g.Count());

            Assert.Equal(new Dictionary<CarCode, int> { [CarCode.OwnCar] = 16, [CarCode.None] = 5 }, counts);
        }

        [Fact]
        public void Without_stored_changes_the_car_status_is_NONE()
        {
            var days = CarBonusCalculator.Preview(Input(November)).Ok().Where(d => d.EmployeeId == Celina);
            Assert.Equal([CarCode.None], days.Select(d => d.CarCode).Distinct());
        }

        [Fact]
        public void Periods_from_LEAD_end_the_day_before_the_next_change_the_last_is_open_ended()
        {
            var bartek = CarStatusPeriod.FromChanges(CarChanges).Where(p => p.EmployeeId == Bartek);
            Assert.Equal(
                [
                    new CarStatusPeriod(Bartek, CarCode.OwnCar, "KR 22222", D("2026-01-01"), D("2026-11-15")),
                    new CarStatusPeriod(Bartek, CarCode.CompanyCar, "WE 900AA", D("2026-11-16"), null),
                ],
                bartek
            );
        }
    }

    public sealed class Step3AmountFromTheDaysRate
    {
        [Fact]
        public void December_rate_is_6_no_car_is_0()
        {
            var changes = CarChanges.Append(new CarStatusChange(Anna, D("2026-12-07"), CarCode.None, null));
            var days = CarBonusCalculator
                .Preview(Input(December, changes))
                .Ok()
                .Where(d => d.EmployeeId == Anna && d.Date <= D("2026-12-08"))
                .Select(d => $"{d.Date.Month}/{d.Date.Day}={d.AmountEur?.ToString(System.Globalization.CultureInfo.InvariantCulture)}");

            Assert.Equal(["12/1=6.00", "12/2=6.00", "12/3=6.00", "12/4=6.00", "12/7=0.00", "12/8=0.00"], days);
        }

        [Fact]
        public void Preview_does_not_hide_a_missing_rate_amount_is_null_not_zero()
        {
            var rates = Rates.Where(r => !(r.RateCode == CarCode.OwnCar && r.ValidFrom == D("2026-12-01"))).ToList();
            var first = CarBonusCalculator.Preview(Input(December, rates: rates)).Ok().First(d => d.EmployeeId == Anna);
            Assert.Null(first.AmountEur);
        }
    }

    public sealed class MonthResult
    {
        private readonly CarBonusResult _november = CarBonusCalculator.Calculate(Input(November)).Ok();

        private CarBonusMonth Of(int employeeId) => _november.Employees.Single(e => e.EmployeeId == employeeId);

        [Fact]
        public void Anna_20_days_with_own_car_at_5_makes_100()
        {
            var anna = Of(Anna);
            Assert.Equal(20, anna.ProjectDays);
            Assert.Equal(20, anna.OwnCarDays);
            Assert.Equal("100.00", Text(anna.TotalEur));
        }

        [Fact]
        public void Bartek_9_own_car_days_at_5_and_11_company_car_days_at_minus_3_makes_12()
        {
            var bartek = Of(Bartek);
            Assert.Equal(20, bartek.ProjectDays);
            Assert.Equal(9, bartek.OwnCarDays);
            Assert.Equal(11, bartek.CompanyCarDays);
            Assert.Equal(0, bartek.NoCarDays);
            Assert.Equal("45.00", Text(bartek.BonusEur));
            Assert.Equal("33.00", Text(bartek.DeductionEur));
            Assert.Equal("12.00", Text(bartek.TotalEur));
        }

        [Fact]
        public void Celina_4_days_without_a_car_all_zeros_but_the_row_exists()
        {
            var celina = Of(Celina);
            Assert.Equal(4, celina.NoCarDays);
            Assert.Equal("0.00", Text(celina.TotalEur));
        }

        [Fact]
        public void Darek_without_a_November_assignment_has_no_row_despite_his_own_car() =>
            Assert.Equal([Anna, Bartek, Celina], _november.Employees.Select(e => e.EmployeeId));

        [Fact]
        public void Days_add_up_to_each_employees_total_44_days_in_November()
        {
            foreach (var e in _november.Employees)
            {
                Assert.Equal(e.ProjectDays, e.Days.Count);
                Assert.Equal(e.TotalEur, e.Days.Sum(d => d.AmountEur));
            }
            Assert.Equal(44, _november.Employees.Sum(e => e.Days.Count));
            Assert.Equal("112.00", Text(_november.TotalEur));
        }

        [Fact]
        public void Recalculating_gives_the_same_result() => Assert.Equal(_november, CarBonusCalculator.Calculate(Input(November)).Ok());

        [Fact]
        public void Annas_December_21_days_without_Dec_24_and_25_at_the_new_rate_6_makes_126()
        {
            var anna = CarBonusCalculator.Calculate(Input(December)).Ok().Employees.Single(e => e.EmployeeId == Anna);
            Assert.Equal(21, anna.ProjectDays);
            Assert.Equal("126.00", Text(anna.TotalEur));
        }

        [Fact]
        public void Correction_Bartek_company_car_from_November_23_14_own_and_6_company_days_makes_52()
        {
            var changes = CarChanges
                .Where(c => !(c.EmployeeId == Bartek && c.EffectiveFrom == D("2026-11-16")))
                .Append(new CarStatusChange(Bartek, D("2026-11-23"), CarCode.CompanyCar, "WE 900AA"));
            var bartek = CarBonusCalculator.Calculate(Input(November, changes)).Ok().Employees.Single(e => e.EmployeeId == Bartek);

            Assert.Equal(14, bartek.OwnCarDays);
            Assert.Equal(6, bartek.CompanyCarDays);
            Assert.Equal("52.00", Text(bartek.TotalEur));
        }
    }

    public sealed class ConfigurationErrors
    {
        [Fact]
        public void Missing_rate_is_an_error_naming_the_rate_and_first_day_not_zero()
        {
            var rates = Rates.Where(r => !(r.RateCode == CarCode.OwnCar && r.ValidFrom == D("2026-12-01"))).ToList();
            var e = CarBonusCalculator.Calculate(Input(December, rates: rates)).Failure().Is<MissingConfiguration>();

            Assert.Equal(["car_bonus.rate_missing"], e.Problems.Select(p => p.Code));
            Assert.Equal("Brak stawki OWN_CAR na dzień 2026-12-01.", e.Problems.Single().Detail);
        }

        [Fact]
        public void Two_rates_on_the_same_day_is_an_error()
        {
            var rates = Rates.Append(new CarRate(CarCode.CompanyCar, D("2026-11-01"), null, -4.00m)).ToList();
            var e = CarBonusCalculator.Calculate(Input(November, rates: rates)).Failure().Is<MissingConfiguration>();
            Assert.Equal("car_bonus.rate_ambiguous", e.Problems.Single().Code);
        }

        [Fact]
        public void Missing_calendar_day_is_an_error()
        {
            var calendar = Calendar.Where(c => c.Date != D("2026-11-30")).ToList();
            var e = CarBonusCalculator.Calculate(Input(November, calendar: calendar)).Failure().Is<MissingConfiguration>();
            Assert.Equal("car_bonus.calendar_missing", e.Problems.Single().Code);
        }
    }

    /// <summary>Amount as text with two decimals - also checks the scale (12.00, not 12), like BigDecimal in Kotlin.</summary>
    private static string Text(decimal amount) => amount.ToString(System.Globalization.CultureInfo.InvariantCulture);
}
