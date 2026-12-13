using Calculations.Domain.CarBonus;
using static Calculations.Domain.Tests.CarBonus.ArticleData;

namespace Calculations.Domain.Tests.CarBonus;

public sealed class CarStatusChangePolicyTests
{
    private static readonly YearMonth[] NovemberClosed = [new(2026, 11)];

    [Fact]
    public void Change_reaching_a_closed_month_is_refused()
    {
        var e = CarStatusChangePolicy.EnsureMonthsOpen(D("2026-11-23"), NovemberClosed).Failure().Is<Conflict>();
        Assert.Equal("car_status.closed_month", e.Problems.Single().Code);
        Assert.Equal(
            "Zmiana od 2026-11-23 zmienia zamknięty miesiąc 2026-11 - najpierw ponowne otwarcie miesiąca.",
            e.Problems.Single().Detail
        );
    }

    [Fact]
    public void Change_from_before_a_closed_month_changes_it_too() =>
        CarStatusChangePolicy.EnsureMonthsOpen(D("2026-10-15"), NovemberClosed).Failure().Is<Conflict>();

    [Fact]
    public void Deleting_a_change_in_a_closed_month_is_refused()
    {
        var e = CarStatusChangePolicy.EnsureMonthsOpen(D("2026-11-16"), NovemberClosed, deleting: true).Failure().Is<Conflict>();
        Assert.StartsWith("Usunięcie zmiany od 2026-11-16", e.Problems.Single().Detail, StringComparison.Ordinal);
    }

    [Fact]
    public void Change_from_December_with_November_closed_is_allowed() =>
        CarStatusChangePolicy.EnsureMonthsOpen(D("2026-12-07"), NovemberClosed).Ok();

    [Fact]
    public void A_car_needs_a_plate_no_car_has_none_all_problems_at_once()
    {
        var e = CarStatusChangePolicy
            .Validate(employeeId: 0, effectiveFrom: D("2026-12-01"), carCode: CarCode.OwnCar, plateNo: "  ")
            .Failure()
            .Is<InvalidData>();
        Assert.Equal(["car_status.employee_invalid", "car_status.plate_required"], e.Problems.Select(p => p.Code));

        CarStatusChangePolicy.Validate(1, D("2026-12-07"), CarCode.None, "WX 11111").Failure().Is<InvalidData>();
    }

    [Fact]
    public void Plate_number_is_trimmed()
    {
        var change = CarStatusChangePolicy.Validate(2, D("2026-11-23"), CarCode.CompanyCar, " WE 900AA ").Ok();
        Assert.Equal("WE 900AA", change.PlateNo);
    }
}
