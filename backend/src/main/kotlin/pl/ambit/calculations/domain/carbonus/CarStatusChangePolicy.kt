package pl.ambit.calculations.domain.carbonus

import java.time.LocalDate
import java.time.YearMonth
import pl.ambit.calculations.domain.ConflictException
import pl.ambit.calculations.domain.InvalidDataException
import pl.ambit.calculations.domain.Problem

/**
 * Zasady zapisu i usunięcia zmiany stanu auta "od dnia".
 * Zmiana od dnia X wpływa na wszystkie miesiące od X do następnej zmiany, więc odmawiamy,
 * gdy którykolwiek miesiąc od X jest zamknięty - zmieniłaby wypłacony wynik.
 * Aplikacja sprawdza to pod blokadą wierszy hr.payroll_month, w tej samej transakcji co zapis.
 */
object CarStatusChangePolicy {
    const val PLATE_NO_MAX_LENGTH = 15

    /** Zbiera wszystkie problemy danych naraz; numer rejestracyjny przycięty, pusty = brak. */
    fun validate(employeeId: Int, effectiveFrom: LocalDate, carCode: CarCode, plateNo: String?): CarStatusChange {
        val plate = plateNo?.trim()?.takeIf { it.isNotEmpty() }
        val problems = buildList {
            if (employeeId <= 0) {
                add(Problem("car_status.employee_invalid", "#/employeeId", "Niepoprawny pracownik."))
            }
            when (carCode) {
                CarCode.NONE -> if (plate != null) {
                    add(Problem("car_status.plate_not_allowed", "#/plateNo", "Brak auta (NONE) nie ma numeru rejestracyjnego."))
                }
                CarCode.OWN_CAR, CarCode.COMPANY_CAR -> if (plate == null) {
                    add(Problem("car_status.plate_required", "#/plateNo", "Auto ($carCode) wymaga numeru rejestracyjnego."))
                }
            }
            if (plate != null && plate.length > PLATE_NO_MAX_LENGTH) {
                add(Problem("car_status.plate_too_long", "#/plateNo", "Numer rejestracyjny ma najwyżej $PLATE_NO_MAX_LENGTH znaków."))
            }
        }
        if (problems.isNotEmpty()) throw InvalidDataException(problems)
        return CarStatusChange(employeeId, effectiveFrom, carCode, plate)
    }

    /** [closedMonths] - zamknięte miesiące (wystarczą te od miesiąca zmiany). */
    fun ensureMonthsOpen(effectiveFrom: LocalDate, closedMonths: Collection<YearMonth>, deleting: Boolean = false) {
        val firstClosed = closedMonths.filter { it >= effectiveFrom.payrollMonth() }.minOrNull() ?: return
        val what = if (deleting) "Usunięcie zmiany" else "Zmiana"
        throw ConflictException(
            Problem(
                "car_status.closed_month",
                "#/effectiveFrom",
                "$what od $effectiveFrom zmienia zamknięty miesiąc $firstClosed - najpierw ponowne otwarcie miesiąca.",
            ),
        )
    }
}
