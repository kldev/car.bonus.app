package pl.ambit.calculations.domain.carbonus

import java.math.BigDecimal
import org.junit.jupiter.api.Assertions.assertEquals
import org.junit.jupiter.api.Test
import pl.ambit.calculations.domain.carbonus.FleetData.EWA
import pl.ambit.calculations.domain.carbonus.FleetData.FILIP
import pl.ambit.calculations.domain.carbonus.FleetData.GOSIA
import pl.ambit.calculations.domain.carbonus.FleetData.HENRYK
import pl.ambit.calculations.domain.carbonus.FleetData.IGOR
import pl.ambit.calculations.domain.carbonus.FleetData.JULIA
import pl.ambit.calculations.domain.carbonus.FleetData.KAMIL
import pl.ambit.calculations.domain.carbonus.FleetData.LENA
import pl.ambit.calculations.domain.carbonus.FleetData.MAREK

/** Grudzień 2026 dla [FleetData]; oczekiwane wartości policzone ręcznie (opis dni i stawek w FleetData). */
class FleetCalculationTest {
    private val result = CarBonusCalculator.calculate(FleetData.input())

    private data class Expected(
        val employeeId: Int,
        val days: Int,
        val own: Int,
        val company: Int,
        val none: Int,
        val bonus: String,
        val deduction: String,
        val total: String,
    )

    @Test
    fun `grudzien - wynik kazdego pracownika`() {
        val expected = listOf(
            Expected(EWA, 21, 0, 21, 0, "0.00", "73.00", "-73.00"),      // 11 x -3 + 10 x -4
            Expected(FILIP, 21, 21, 0, 0, "126.00", "0.00", "126.00"),   // 21 x 6, dwa projekty liczone raz
            Expected(GOSIA, 10, 0, 10, 0, "0.00", "33.00", "-33.00"),    // 7-11, 14-15: 7 x -3; 16-18: 3 x -4
            Expected(HENRYK, 21, 0, 8, 13, "0.00", "24.00", "-24.00"),   // 1-4, 7-10: 8 x -3; od 11.12 bez auta
            Expected(IGOR, 21, 8, 13, 0, "48.00", "49.00", "-1.00"),     // 8 x 6; 11, 14, 15: 3 x -3; od 16.12: 10 x -4
            Expected(JULIA, 12, 0, 12, 0, "0.00", "46.00", "-46.00"),    // 14-15: 2 x -3; od 16.12: 10 x -4
            Expected(KAMIL, 4, 0, 4, 0, "0.00", "12.00", "-12.00"),      // 1-4.12: 4 x -3
            Expected(LENA, 21, 0, 0, 21, "0.00", "0.00", "0.00"),        // bez auta: zera, ale wiersz jest
        )

        val actual = result.employees.map {
            Expected(
                it.employeeId, it.projectDays, it.ownCarDays, it.companyCarDays, it.noCarDays,
                it.bonusEur.toPlainString(), it.deductionEur.toPlainString(), it.totalEur.toPlainString(),
            )
        }

        println(report())
        assertEquals(expected, actual)
    }

    @Test
    fun `Marek (tylko swieta i weekend) i Natalia (od stycznia) nie maja wiersza`() {
        assertEquals((EWA..LENA).toList(), result.employees.map { it.employeeId })
    }

    @Test
    fun `suma miesiaca i liczba dni`() {
        assertEquals(BigDecimal("-63.00"), result.totalEur)
        assertEquals(131, result.employees.sumOf { it.days.size })
        result.employees.forEach { e ->
            assertEquals(e.totalEur, e.days.fold(BigDecimal("0.00")) { acc, d -> acc + d.amountEur })
        }
    }

    @Test
    fun `wszystkie dni - Marek ma 4 dni bez auta (24-27 grudnia)`() {
        val marek = CarBonusCalculator.calculate(FleetData.input(workingDaysOnly = false)).employees.single { it.employeeId == MAREK }
        assertEquals(4, marek.noCarDays)
        assertEquals(BigDecimal("0.00"), marek.totalEur)
    }

    @Test
    fun `zmiana stawki sluzbowej w trakcie miesiaca - Igor 15 i 16 grudnia`() {
        val igor = result.employees.single { it.employeeId == IGOR }.days.associateBy { it.date.dayOfMonth }
        assertEquals(BigDecimal("6.00"), igor.getValue(10).amountEur)    // ostatni dzień własnym autem
        assertEquals(BigDecimal("-3.00"), igor.getValue(15).amountEur)
        assertEquals(BigDecimal("-4.00"), igor.getValue(16).amountEur)
    }

    private fun report(): String = buildString {
        appendLine("Grudzień 2026 - ${result.employees.size} pracowników z wynikiem")
        appendLine("%-3s %-8s %5s %5s %5s %5s %8s %8s %8s".format("id", "imię", "dni", "wł.", "służ.", "brak", "bonus", "potr.", "razem"))
        result.employees.forEach {
            appendLine(
                "%-3d %-8s %5d %5d %5d %5d %8s %8s %8s".format(
                    it.employeeId, FleetData.names.getValue(it.employeeId), it.projectDays, it.ownCarDays,
                    it.companyCarDays, it.noCarDays, it.bonusEur, it.deductionEur, it.totalEur,
                ),
            )
        }
        append("SUMA %55s".format(result.totalEur))
    }
}
