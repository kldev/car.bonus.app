package pl.ambit.calculations.application.carbonus

import jakarta.enterprise.context.ApplicationScoped
import jakarta.transaction.Transactional
import java.time.Clock
import java.time.YearMonth
import pl.ambit.calculations.application.port.CarBonusInputs
import pl.ambit.calculations.application.port.CarBonusMonthItem
import pl.ambit.calculations.application.port.CarBonusQueries
import pl.ambit.calculations.application.port.CarBonusResults
import pl.ambit.calculations.application.port.PayrollMonthAction
import pl.ambit.calculations.application.port.PayrollMonths
import pl.ambit.calculations.domain.carbonus.CarBonusCalculator
import pl.ambit.calculations.domain.carbonus.CarBonusDay
import pl.ambit.calculations.infrastructure.CurrentPerson

data class CalculateCarBonus(val month: YearMonth, val employeeId: Int?, val workingDaysOnly: Boolean)

/**
 * Liczenie i zapis miesiąca w jednej transakcji (wyjątek = rollback, poprzedni wynik zostaje):
 * 1. blokada wiersza miesiąca (albo jego utworzenie) i odmowa, gdy zamknięty,
 * 2. wyliczenie w Kotlinie (brak kalendarza / stawki = błąd, nic nie zapisane),
 * 3. usunięcie poprzedniego wyniku (miesiąca albo pracownika) i wstawienie nowego - ponowne liczenie daje to samo,
 * 4. wpis do historii.
 * Blokada jest przed odczytem danych: zmiana stanu auta i zamknięcie czekają na koniec zapisu.
 */
@ApplicationScoped
class CalculateCarBonusHandler(
    private val inputs: CarBonusInputs,
    private val months: PayrollMonths,
    private val results: CarBonusResults,
    private val queries: CarBonusQueries,
    private val person: CurrentPerson,
    private val clock: Clock,
) {
    @Transactional
    fun handle(command: CalculateCarBonus): List<CarBonusMonthItem> {
        val payrollMonth = months.lock(command.month) ?: months.create(command.month)
        payrollMonth.ensureOpenForCalculation()

        val result = CarBonusCalculator.calculate(inputs.load(command.month, command.employeeId, command.workingDaysOnly))

        val now = clock.instant()
        results.replace(result, command.employeeId, person.login, now)
        val detail = buildString {
            append("pracowników: ${result.employees.size}")
            command.employeeId?.let { append(", tylko employee_id = $it") }
        }
        months.log(command.month, PayrollMonthAction.CALCULATED, person.login, now, detail)

        return queries.months(command.month, command.employeeId)
    }
}

/** Podgląd dzień po dniu bez zapisu; brak stawki widać jako amountEur null. */
@ApplicationScoped
class PreviewCarBonusHandler(private val inputs: CarBonusInputs) {
    fun handle(command: CalculateCarBonus): List<CarBonusDay> =
        CarBonusCalculator.preview(inputs.load(command.month, command.employeeId, command.workingDaysOnly))
}
