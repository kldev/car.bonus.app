package pl.ambit.calculations.domain.carbonus

import java.time.YearMonth
import org.junit.jupiter.api.Assertions.assertEquals
import org.junit.jupiter.api.Test
import org.junit.jupiter.api.assertDoesNotThrow
import org.junit.jupiter.api.assertThrows
import pl.ambit.calculations.domain.ConflictException
import pl.ambit.calculations.domain.InvalidDataException
import pl.ambit.calculations.domain.carbonus.ArticleData.d

class CarStatusChangePolicyTest {
    private val novemberClosed = listOf(YearMonth.of(2026, 11))

    @Test
    fun `zmiana siegajaca zamknietego miesiaca jest odrzucana`() {
        val e = assertThrows<ConflictException> { CarStatusChangePolicy.ensureMonthsOpen(d("2026-11-23"), novemberClosed) }
        assertEquals("car_status.closed_month", e.problems.single().code)
        assertEquals(
            "Zmiana od 2026-11-23 zmienia zamknięty miesiąc 2026-11 - najpierw ponowne otwarcie miesiąca.",
            e.problems.single().detail,
        )
    }

    @Test
    fun `zmiana sprzed zamknietego miesiaca tez go zmienia`() {
        assertThrows<ConflictException> { CarStatusChangePolicy.ensureMonthsOpen(d("2026-10-15"), novemberClosed) }
    }

    @Test
    fun `usuniecie zmiany w zamknietym miesiacu jest odrzucane`() {
        val e = assertThrows<ConflictException> {
            CarStatusChangePolicy.ensureMonthsOpen(d("2026-11-16"), novemberClosed, deleting = true)
        }
        assertEquals(true, e.problems.single().detail.startsWith("Usunięcie zmiany od 2026-11-16"))
    }

    @Test
    fun `zmiana od grudnia przy zamknietym listopadzie przechodzi`() {
        assertDoesNotThrow { CarStatusChangePolicy.ensureMonthsOpen(d("2026-12-07"), novemberClosed) }
    }

    @Test
    fun `auto wymaga numeru, brak auta go nie ma - wszystkie problemy naraz`() {
        val e = assertThrows<InvalidDataException> {
            CarStatusChangePolicy.validate(employeeId = 0, effectiveFrom = d("2026-12-01"), carCode = CarCode.OWN_CAR, plateNo = "  ")
        }
        assertEquals(listOf("car_status.employee_invalid", "car_status.plate_required"), e.problems.map { it.code })

        assertThrows<InvalidDataException> { CarStatusChangePolicy.validate(1, d("2026-12-07"), CarCode.NONE, "WX 11111") }
    }

    @Test
    fun `numer rejestracyjny jest przycinany`() {
        val change = CarStatusChangePolicy.validate(2, d("2026-11-23"), CarCode.COMPANY_CAR, " WE 900AA ")
        assertEquals("WE 900AA", change.plateNo)
    }
}
