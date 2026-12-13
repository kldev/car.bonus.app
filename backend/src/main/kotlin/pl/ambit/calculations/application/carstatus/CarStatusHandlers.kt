package pl.ambit.calculations.application.carstatus

import jakarta.enterprise.context.ApplicationScoped
import jakarta.transaction.Transactional
import java.time.Clock
import java.time.LocalDate
import pl.ambit.calculations.application.port.CarStatusChanges
import pl.ambit.calculations.application.port.Employees
import pl.ambit.calculations.application.port.PayrollMonths
import pl.ambit.calculations.domain.NotFoundException
import pl.ambit.calculations.domain.Problem
import pl.ambit.calculations.domain.carbonus.CarCode
import pl.ambit.calculations.domain.carbonus.CarStatusChangePolicy
import pl.ambit.calculations.domain.carbonus.payrollMonth
import pl.ambit.calculations.infrastructure.CurrentPerson

data class SetCarStatus(val employeeId: Int, val effectiveFrom: LocalDate, val carCode: CarCode, val plateNo: String?)

/**
 * Zapis zmiany stanu auta "od dnia" (ta sama data = poprawka wpisu).
 * Odmowa, gdy zmiana sięga zamkniętego miesiąca - sprawdzenie pod blokadą miesięcy od daty zmiany,
 * więc zamknięcie i zmiana nie przejdą obok siebie.
 */
@ApplicationScoped
class SetCarStatusHandler(
    private val employees: Employees,
    private val months: PayrollMonths,
    private val changes: CarStatusChanges,
    private val person: CurrentPerson,
    private val clock: Clock,
) {
    /** true = nowy wpis, false = poprawiony istniejący. */
    @Transactional
    fun handle(command: SetCarStatus): Boolean {
        val change = CarStatusChangePolicy.validate(command.employeeId, command.effectiveFrom, command.carCode, command.plateNo)
        ensureEmployeeExists(employees, command.employeeId)
        CarStatusChangePolicy.ensureMonthsOpen(change.effectiveFrom, months.lockClosedFrom(change.effectiveFrom.payrollMonth()))
        return changes.upsert(change, person.login, clock.instant())
    }
}

/** Usunięcie błędnego wpisu; te same zasady co przy zapisie. */
@ApplicationScoped
class DeleteCarStatusHandler(
    private val months: PayrollMonths,
    private val changes: CarStatusChanges,
) {
    @Transactional
    fun handle(employeeId: Int, effectiveFrom: LocalDate) {
        CarStatusChangePolicy.ensureMonthsOpen(effectiveFrom, months.lockClosedFrom(effectiveFrom.payrollMonth()), deleting = true)
        if (!changes.delete(employeeId, effectiveFrom)) {
            throw NotFoundException(
                Problem("car_status.not_found", null, "Brak zmiany stanu auta pracownika $employeeId od $effectiveFrom."),
            )
        }
    }
}

internal fun ensureEmployeeExists(employees: Employees, employeeId: Int) {
    if (!employees.exists(employeeId)) {
        throw NotFoundException(Problem("employee.not_found", "#/employeeId", "Brak pracownika $employeeId."))
    }
}
