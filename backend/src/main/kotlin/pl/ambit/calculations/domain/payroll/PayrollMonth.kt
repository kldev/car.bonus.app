package pl.ambit.calculations.domain.payroll

import java.time.Instant
import java.time.YearMonth
import pl.ambit.calculations.domain.ConflictException
import pl.ambit.calculations.domain.InvalidDataException
import pl.ambit.calculations.domain.Problem

/**
 * Miesiąc rozliczeniowy (hr.payroll_month): powstaje przy pierwszym liczeniu, po wypłacie zamknięty.
 * Zamkniętego nie liczymy ani nie zmieniamy wstecz; ponowne otwarcie tylko z powodem.
 * Stan sprawdza aplikacja pod blokadą wiersza miesiąca, w transakcji zapisu.
 */
class PayrollMonth private constructor(val month: YearMonth, closedAt: Instant?, closedBy: String?) {
    var closedAt: Instant? = closedAt
        private set
    var closedBy: String? = closedBy
        private set

    val isClosed: Boolean get() = closedAt != null

    /** Przed zapisem wyniku: zamknięty miesiąc = odmowa (w artykule 50104). */
    fun ensureOpenForCalculation() {
        if (isClosed) {
            throw ConflictException(
                Problem("payroll_month.closed", null, "Miesiąc $month jest zamknięty - przeliczenie wymaga ponownego otwarcia."),
            )
        }
    }

    /** 50113: drugie zamknięcie. */
    fun close(by: String, at: Instant) {
        require(by.isNotBlank()) { "closedBy must not be blank" }
        if (isClosed) {
            throw ConflictException(Problem("payroll_month.already_closed", null, "Miesiąc $month jest już zamknięty."))
        }
        closedAt = at
        closedBy = by
    }

    /** 50122: powód krótszy niż [MIN_REASON_LENGTH]; 50123: miesiąc nie jest zamknięty. Zwraca przycięty powód do historii. */
    fun reopen(reason: String?): String {
        val trimmed = reason?.trim().orEmpty()
        if (trimmed.length < MIN_REASON_LENGTH) {
            throw InvalidDataException(
                listOf(
                    Problem(
                        "payroll_month.reopen_reason_required",
                        "#/reason",
                        "Podaj powód ponownego otwarcia (co najmniej $MIN_REASON_LENGTH znaków).",
                    ),
                ),
            )
        }
        if (!isClosed) {
            throw ConflictException(Problem("payroll_month.not_closed", null, "Miesiąc $month nie jest zamknięty."))
        }
        closedAt = null
        closedBy = null
        return trimmed
    }

    companion object {
        const val MIN_REASON_LENGTH = 10

        /** Pierwsze liczenie miesiąca. */
        fun open(month: YearMonth) = PayrollMonth(month, closedAt = null, closedBy = null)

        fun reconstitute(month: YearMonth, closedAt: Instant?, closedBy: String?): PayrollMonth {
            require((closedAt == null) == (closedBy == null)) { "closedAt and closedBy are set together" }
            return PayrollMonth(month, closedAt, closedBy)
        }

        /** 50112: zamknąć można tylko miesiąc, który był liczony - nie zamkniesz pustego przez pomyłkę w dacie. */
        fun requireCalculated(month: YearMonth, existing: PayrollMonth?): PayrollMonth =
            existing ?: throw ConflictException(
                Problem("payroll_month.not_calculated", null, "Miesiąc $month nie był liczony - najpierw wylicz bonus."),
            )
    }
}
