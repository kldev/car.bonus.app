package pl.ambit.calculations.application.payroll

import jakarta.enterprise.context.ApplicationScoped
import jakarta.transaction.Transactional
import java.time.Clock
import java.time.YearMonth
import pl.ambit.calculations.application.port.CarBonusResults
import pl.ambit.calculations.application.port.PayrollMonthAction
import pl.ambit.calculations.application.port.PayrollMonths
import pl.ambit.calculations.domain.payroll.PayrollMonth
import pl.ambit.calculations.infrastructure.CurrentPerson

/** Zamknięcie po wypłacie: tylko miesiąc liczony i jeszcze otwarty; czeka na trwające liczenie (blokada). */
@ApplicationScoped
class ClosePayrollMonthHandler(
    private val months: PayrollMonths,
    private val results: CarBonusResults,
    private val person: CurrentPerson,
    private val clock: Clock,
) {
    @Transactional
    fun handle(month: YearMonth) {
        val payrollMonth = PayrollMonth.requireCalculated(month, months.lock(month))
        val now = clock.instant()
        payrollMonth.close(person.login, now)
        months.save(payrollMonth)

        val summary = results.summary(month)
        months.log(
            month, PayrollMonthAction.CLOSED, person.login, now,
            "pracowników: ${summary.employeeCount}, suma EUR: ${summary.totalEur.toPlainString()}",
        )
    }
}

/** Ponowne otwarcie tylko z powodem - korekta po wypłacie to zdarzenie, które ktoś musi wyjaśnić. */
@ApplicationScoped
class ReopenPayrollMonthHandler(
    private val months: PayrollMonths,
    private val person: CurrentPerson,
    private val clock: Clock,
) {
    @Transactional
    fun handle(month: YearMonth, reason: String?) {
        val payrollMonth = PayrollMonth.requireCalculated(month, months.lock(month))
        val trimmedReason = payrollMonth.reopen(reason)
        months.save(payrollMonth)
        months.log(month, PayrollMonthAction.REOPENED, person.login, clock.instant(), trimmedReason)
    }
}
