namespace Calculations.Domain.CarBonus;

/// <summary>
/// Rules for saving and deleting a car status change "from a day".
/// A change from day X affects every month from X to the next change, so it is refused
/// when any month from X on is closed - it would change a result that was already paid.
/// The application checks this while holding locks on hr.payroll_month rows, in the same transaction as the write.
/// </summary>
public static class CarStatusChangePolicy
{
    private const int PlateNoMaxLength = 15;

    /// <summary>Collects all data problems at once; the plate number is trimmed, empty = none.</summary>
    public static Result<CarStatusChange> Validate(int employeeId, DateOnly effectiveFrom, CarCode carCode, string? plateNo)
    {
        var plate = string.IsNullOrWhiteSpace(plateNo) ? null : plateNo.Trim();
        var problems = new List<Problem>();
        if (employeeId <= 0)
            problems.Add(new Problem("car_status.employee_invalid", "#/employeeId", "Niepoprawny pracownik."));
        switch (carCode)
        {
            case CarCode.None when plate is not null:
                problems.Add(new Problem("car_status.plate_not_allowed", "#/plateNo", "Brak auta (NONE) nie ma numeru rejestracyjnego."));
                break;
            case CarCode.OwnCar or CarCode.CompanyCar when plate is null:
                problems.Add(
                    new Problem("car_status.plate_required", "#/plateNo", $"Auto ({carCode.ToCode()}) wymaga numeru rejestracyjnego.")
                );
                break;
        }
        if (plate is not null && plate.Length > PlateNoMaxLength)
            problems.Add(
                new Problem("car_status.plate_too_long", "#/plateNo", $"Numer rejestracyjny ma najwyżej {PlateNoMaxLength} znaków.")
            );

        if (problems.Count > 0)
            return Fail.Invalid(problems);
        return new CarStatusChange(employeeId, effectiveFrom, carCode, plate);
    }

    /// <summary><paramref name="closedMonths"/> - closed months (those from the change's month on are enough).</summary>
    public static Result<Done> EnsureMonthsOpen(DateOnly effectiveFrom, IEnumerable<YearMonth> closedMonths, bool deleting = false)
    {
        var from = effectiveFrom.PayrollMonth();
        var touched = closedMonths.Where(m => m >= from).Order().ToList();
        if (touched.Count == 0)
            return Done.Value;
        var what = deleting ? "Usunięcie zmiany" : "Zmiana";
        return Fail.Conflict(
            new Problem(
                "car_status.closed_month",
                "#/effectiveFrom",
                $"{what} od {effectiveFrom.Iso()} zmienia zamknięty miesiąc {touched[0]} - najpierw ponowne otwarcie miesiąca."
            )
        );
    }
}
