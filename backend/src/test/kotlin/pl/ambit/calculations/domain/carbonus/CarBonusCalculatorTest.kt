package pl.ambit.calculations.domain.carbonus

import org.junit.jupiter.api.Assertions.assertEquals
import org.junit.jupiter.api.Assertions.assertNull
import org.junit.jupiter.api.Nested
import org.junit.jupiter.api.Test
import org.junit.jupiter.api.assertThrows
import pl.ambit.calculations.domain.MissingConfigurationException
import pl.ambit.calculations.domain.carbonus.ArticleData.ANNA
import pl.ambit.calculations.domain.carbonus.ArticleData.BARTEK
import pl.ambit.calculations.domain.carbonus.ArticleData.CELINA
import pl.ambit.calculations.domain.carbonus.ArticleData.DAREK
import pl.ambit.calculations.domain.carbonus.ArticleData.DECEMBER
import pl.ambit.calculations.domain.carbonus.ArticleData.NOVEMBER
import pl.ambit.calculations.domain.carbonus.ArticleData.d
import pl.ambit.calculations.domain.carbonus.ArticleData.eur
import pl.ambit.calculations.domain.carbonus.ArticleData.input

/** Oczekiwane wartości policzone ręcznie z kalendarza (artykuł, sekcje 5 i 6). Listopad 2026: 20 dni roboczych. */
class CarBonusCalculatorTest {

    @Nested
    inner class `krok 1 - dni na projekcie` {
        private fun count(employeeId: Int, workingDaysOnly: Boolean) =
            CarBonusCalculator.projectDays(NOVEMBER, ArticleData.calendar, ArticleData.assignments, workingDaysOnly)
                .count { it.employeeId == employeeId }

        @Test
        fun `dwa przypisania naraz daja jeden dzien - Bartek 20 roboczych, nie 29`() = assertEquals(20, count(BARTEK, true))

        @Test
        fun `bez filtra dni roboczych Bartek ma caly listopad`() = assertEquals(30, count(BARTEK, false))

        @Test
        fun `Celina 9-13 listopada bez swieta 11 listopada to 4 dni`() = assertEquals(4, count(CELINA, true))

        @Test
        fun `Darek skonczyl w pazdzierniku - brak dni`() = assertEquals(0, count(DAREK, true))
    }

    @Nested
    inner class `krok 2 - stan auta` {
        @Test
        fun `Anna w grudniu po oddaniu auta 7 i powrocie 14 grudnia - 16 dni z autem, 5 bez`() {
            val changes = ArticleData.carChanges +
                CarStatusChange(ANNA, d("2026-12-07"), CarCode.NONE, null) +
                CarStatusChange(ANNA, d("2026-12-14"), CarCode.OWN_CAR, "WX 11111")
            val input = input(DECEMBER, changes = changes)
            val projectDays = CarBonusCalculator.projectDays(DECEMBER, input.calendar, input.assignments, true)
                .filter { it.employeeId == ANNA }

            val counts = CarBonusCalculator.carDays(projectDays, input.carStatusPeriods).groupingBy { it.carCode }.eachCount()

            assertEquals(mapOf(CarCode.OWN_CAR to 16, CarCode.NONE to 5), counts)
        }

        @Test
        fun `bez zapisanych zmian stan auta to NONE`() {
            val days = CarBonusCalculator.preview(input(NOVEMBER)).filter { it.employeeId == CELINA }
            assertEquals(setOf(CarCode.NONE), days.map { it.carCode }.toSet())
        }

        @Test
        fun `okresy z LEAD - koniec dzien przed nastepna zmiana, ostatni bez konca`() {
            val bartek = CarStatusPeriod.fromChanges(ArticleData.carChanges).filter { it.employeeId == BARTEK }
            assertEquals(
                listOf(
                    CarStatusPeriod(BARTEK, CarCode.OWN_CAR, "KR 22222", d("2026-01-01"), d("2026-11-15")),
                    CarStatusPeriod(BARTEK, CarCode.COMPANY_CAR, "WE 900AA", d("2026-11-16"), null),
                ),
                bartek,
            )
        }
    }

    @Nested
    inner class `krok 3 - kwota ze stawki dnia` {
        @Test
        fun `grudzien - stawka 6, brak auta 0`() {
            val changes = ArticleData.carChanges + CarStatusChange(ANNA, d("2026-12-07"), CarCode.NONE, null)
            val days = CarBonusCalculator.preview(input(DECEMBER, changes = changes))
                .filter { it.employeeId == ANNA && it.date <= d("2026-12-08") }
                .map { "${it.date.monthValue}/${it.date.dayOfMonth}=${it.amountEur}" }

            assertEquals(listOf("12/1=6.00", "12/2=6.00", "12/3=6.00", "12/4=6.00", "12/7=0.00", "12/8=0.00"), days)
        }

        @Test
        fun `podglad nie ukrywa braku stawki - amount null zamiast zera`() {
            val rates = ArticleData.rates.filterNot { it.rateCode == CarCode.OWN_CAR && it.validFrom == d("2026-12-01") }
            val first = CarBonusCalculator.preview(input(DECEMBER, rates = rates)).first { it.employeeId == ANNA }
            assertNull(first.amountEur)
        }
    }

    @Nested
    inner class `wynik miesiaca` {
        private val november = CarBonusCalculator.calculate(input(NOVEMBER))
        private fun of(employeeId: Int) = november.employees.single { it.employeeId == employeeId }

        @Test
        fun `Anna - 20 dni wlasnym autem po 5 = 100`() {
            val anna = of(ANNA)
            assertEquals(20, anna.projectDays)
            assertEquals(20, anna.ownCarDays)
            assertEquals(eur("100.00"), anna.totalEur)
        }

        @Test
        fun `Bartek - 9 dni wlasnym po 5, 11 firmowym po -3 = 12`() {
            val bartek = of(BARTEK)
            assertEquals(20, bartek.projectDays)
            assertEquals(9, bartek.ownCarDays)
            assertEquals(11, bartek.companyCarDays)
            assertEquals(0, bartek.noCarDays)
            assertEquals(eur("45.00"), bartek.bonusEur)
            assertEquals(eur("33.00"), bartek.deductionEur)
            assertEquals(eur("12.00"), bartek.totalEur)
        }

        @Test
        fun `Celina - 4 dni bez auta, same zera, ale wiersz jest`() {
            val celina = of(CELINA)
            assertEquals(4, celina.noCarDays)
            assertEquals(eur("0.00"), celina.totalEur)
        }

        @Test
        fun `Darek bez przypisania w listopadzie - brak wiersza mimo wlasnego auta`() {
            assertEquals(listOf(ANNA, BARTEK, CELINA), november.employees.map { it.employeeId })
        }

        @Test
        fun `dni zgadzaja sie z suma dla kazdego pracownika - 44 dni w listopadzie`() {
            november.employees.forEach { e ->
                assertEquals(e.projectDays, e.days.size)
                assertEquals(e.totalEur, e.days.fold(eur("0.00")) { acc, d -> acc + d.amountEur })
            }
            assertEquals(44, november.employees.sumOf { it.days.size })
            assertEquals(eur("112.00"), november.totalEur)
        }

        @Test
        fun `ponowne wyliczenie daje ten sam wynik`() = assertEquals(november, CarBonusCalculator.calculate(input(NOVEMBER)))

        @Test
        fun `grudzien Anny - 21 dni (bez 24 i 25 grudnia) po nowej stawce 6 = 126`() {
            val anna = CarBonusCalculator.calculate(input(DECEMBER)).employees.single { it.employeeId == ANNA }
            assertEquals(21, anna.projectDays)
            assertEquals(eur("126.00"), anna.totalEur)
        }

        @Test
        fun `korekta - auto firmowe Bartka od 23 listopada - 14 dni wlasnym, 6 firmowym = 52`() {
            val changes = ArticleData.carChanges.filterNot { it.employeeId == BARTEK && it.effectiveFrom == d("2026-11-16") } +
                CarStatusChange(BARTEK, d("2026-11-23"), CarCode.COMPANY_CAR, "WE 900AA")
            val bartek = CarBonusCalculator.calculate(input(NOVEMBER, changes = changes)).employees.single { it.employeeId == BARTEK }

            assertEquals(14, bartek.ownCarDays)
            assertEquals(6, bartek.companyCarDays)
            assertEquals(eur("52.00"), bartek.totalEur)
        }
    }

    @Nested
    inner class `brak konfiguracji` {
        @Test
        fun `brak stawki to blad z nazwa stawki i pierwszym dniem, nie zero`() {
            val rates = ArticleData.rates.filterNot { it.rateCode == CarCode.OWN_CAR && it.validFrom == d("2026-12-01") }
            val e = assertThrows<MissingConfigurationException> { CarBonusCalculator.calculate(input(DECEMBER, rates = rates)) }

            assertEquals(listOf("car_bonus.rate_missing"), e.problems.map { it.code })
            assertEquals("Brak stawki OWN_CAR na dzień 2026-12-01.", e.problems.single().detail)
        }

        @Test
        fun `dwie stawki na ten sam dzien to blad`() {
            val rates = ArticleData.rates + CarRate(CarCode.COMPANY_CAR, d("2026-11-01"), null, eur("-4.00"))
            val e = assertThrows<MissingConfigurationException> { CarBonusCalculator.calculate(input(NOVEMBER, rates = rates)) }
            assertEquals("car_bonus.rate_ambiguous", e.problems.single().code)
        }

        @Test
        fun `brak dnia miesiaca w kalendarzu to blad`() {
            val calendar = ArticleData.calendar.filterNot { it.date == d("2026-11-30") }
            val e = assertThrows<MissingConfigurationException> { CarBonusCalculator.calculate(input(NOVEMBER, calendar = calendar)) }
            assertEquals("car_bonus.calendar_missing", e.problems.single().code)
        }
    }
}
