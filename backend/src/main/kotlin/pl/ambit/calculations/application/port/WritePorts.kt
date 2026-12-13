package pl.ambit.calculations.application.port

import java.math.BigDecimal
import java.time.Instant
import java.time.LocalDate
import java.time.YearMonth
import pl.ambit.calculations.domain.carbonus.CarBonusInput
import pl.ambit.calculations.domain.carbonus.CarBonusResult
import pl.ambit.calculations.domain.carbonus.CarStatusChange
import pl.ambit.calculations.domain.payroll.PayrollMonth

/** Dane wejściowe wyliczenia: kalendarz miesiąca, przypisania, okresy auta (widok) i stawki. */
interface CarBonusInputs {
    /** [employeeId] null = wszyscy. */
    fun load(month: YearMonth, employeeId: Int?, workingDaysOnly: Boolean): CarBonusInput
}

/**
 * Miesiące rozliczeniowe. Metody `lock…` blokują wiersze (UPDLOCK, HOLDLOCK) do końca transakcji:
 * zamknięcie, liczenie i zmiana stanu auta nie przejdą obok siebie. HOLDLOCK blokuje też wiersz,
 * którego jeszcze nie ma - dwa pierwsze liczenia miesiąca naraz nie wstawią go dwa razy.
 */
interface PayrollMonths {
    fun lock(month: YearMonth): PayrollMonth?

    /** Zamknięte miesiące od [from] włącznie, pod blokadą. */
    fun lockClosedFrom(from: YearMonth): List<YearMonth>

    fun create(month: YearMonth): PayrollMonth

    fun save(month: PayrollMonth)

    fun log(month: YearMonth, action: PayrollMonthAction, by: String, at: Instant, detail: String?)
}

enum class PayrollMonthAction(val code: String) {
    CALCULATED("calculated"),
    CLOSED("closed"),
    REOPENED("reopened"),
}

/** Zapis wyniku: suma pracownika (hr.car_bonus_month) i jego dni (hr.car_bonus_day). */
interface CarBonusResults {
    /** Usuwa wynik miesiąca (albo jednego pracownika; dni kaskadą) i wstawia nowy. */
    fun replace(result: CarBonusResult, employeeId: Int?, by: String, at: Instant)

    fun summary(month: YearMonth): MonthSummary
}

data class MonthSummary(val employeeCount: Int, val totalEur: BigDecimal)

interface CarStatusChanges {
    /** Ta sama data = poprawka wpisu. Zwraca true, gdy wpis powstał, false, gdy był poprawiony. */
    fun upsert(change: CarStatusChange, by: String, at: Instant): Boolean

    /** false = nie było takiego wpisu. */
    fun delete(employeeId: Int, effectiveFrom: LocalDate): Boolean
}

interface Employees {
    fun exists(employeeId: Int): Boolean
}
