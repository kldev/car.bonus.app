package pl.ambit.calculations.domain.payroll

import java.time.Instant
import java.time.YearMonth
import org.junit.jupiter.api.Assertions.assertEquals
import org.junit.jupiter.api.Assertions.assertFalse
import org.junit.jupiter.api.Assertions.assertTrue
import org.junit.jupiter.api.Test
import org.junit.jupiter.api.assertThrows
import pl.ambit.calculations.domain.ConflictException
import pl.ambit.calculations.domain.InvalidDataException

class PayrollMonthTest {
    private val november = YearMonth.of(2026, 11)
    private val at = Instant.parse("2026-12-13T07:02:12Z")

    private fun closed() = PayrollMonth.open(november).apply { close("ksiegowosc", at) }

    @Test
    fun `liczenie zamknietego miesiaca jest odrzucane`() {
        val e = assertThrows<ConflictException> { closed().ensureOpenForCalculation() }
        assertEquals("payroll_month.closed", e.problems.single().code)
    }

    @Test
    fun `drugie zamkniecie jest odrzucane`() {
        val e = assertThrows<ConflictException> { closed().close("ksiegowosc", at) }
        assertEquals("payroll_month.already_closed", e.problems.single().code)
    }

    @Test
    fun `zamkniecie nieliczonego miesiaca jest odrzucane`() {
        val e = assertThrows<ConflictException> { PayrollMonth.requireCalculated(YearMonth.of(2027, 1), existing = null) }
        assertEquals("payroll_month.not_calculated", e.problems.single().code)
    }

    @Test
    fun `otwarcie bez powodu jest odrzucane`() {
        val e = assertThrows<InvalidDataException> { closed().reopen("bo tak") }
        assertEquals("payroll_month.reopen_reason_required", e.problems.single().code)
    }

    @Test
    fun `otwarcie otwartego miesiaca jest odrzucane`() {
        val e = assertThrows<ConflictException> { PayrollMonth.open(november).reopen("Korekta: auto firmowe od 23.11") }
        assertEquals("payroll_month.not_closed", e.problems.single().code)
    }

    @Test
    fun `zamkniecie, otwarcie z powodem i ponowne liczenie`() {
        val month = closed()
        assertTrue(month.isClosed)

        val reason = month.reopen("  Korekta: auto firmowe Bartka wydane 23.11, nie 16.11 ")

        assertEquals("Korekta: auto firmowe Bartka wydane 23.11, nie 16.11", reason)
        assertFalse(month.isClosed)
        month.ensureOpenForCalculation()
    }
}
