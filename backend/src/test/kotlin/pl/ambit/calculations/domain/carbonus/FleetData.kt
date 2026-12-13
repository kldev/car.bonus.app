package pl.ambit.calculations.domain.carbonus

import java.math.BigDecimal
import java.time.LocalDate
import java.time.YearMonth

/**
 * Drugi zestaw: 10 pracowników, 5 projektów, 5 aut służbowych, 2 prywatne, grudzień 2026.
 *
 * Grudzień 2026: 21 dni roboczych (23 pon.-pt. minus 24 i 25.12; 26.12 to sobota).
 *   do 15.12: 1-4, 7-11, 14-15         = 11 dni
 *   od 16.12: 16-18, 21-23, 28-31      = 10 dni
 * Stawki: własne auto 6.00 (od 1.12), służbowe -3.00 do 15.12 i -4.00 od 16.12 (zmiana stawki w trakcie miesiąca).
 *
 * Auta służbowe: WE 101AA (Ewa), WE 102AA (Gosia), WE 103AA (Henryk do 10.12, potem Igor),
 *                WE 104AA (Julia od 14.12), WE 105AA (Kamil do 4.12, Natalia od 4.01.2027).
 * Auta prywatne: KR 55501 (Filip), GD 55502 (Igor do 10.12).
 */
object FleetData {
    const val EWA = 1
    const val FILIP = 2
    const val GOSIA = 3
    const val HENRYK = 4
    const val IGOR = 5
    const val JULIA = 6
    const val KAMIL = 7
    const val LENA = 8
    const val MAREK = 9
    const val NATALIA = 10

    val names = mapOf(
        EWA to "Ewa", FILIP to "Filip", GOSIA to "Gosia", HENRYK to "Henryk", IGOR to "Igor",
        JULIA to "Julia", KAMIL to "Kamil", LENA to "Lena", MAREK to "Marek", NATALIA to "Natalia",
    )

    val DECEMBER: YearMonth = YearMonth.of(2026, 12)

    private val holidays = setOf(
        d("2026-11-01"), d("2026-11-11"), d("2026-12-24"), d("2026-12-25"), d("2026-12-26"),
        d("2027-01-01"), d("2027-01-06"),
    )

    val calendar: List<CalendarDay> = generateSequence(d("2026-11-01")) { it.plusDays(1) }
        .takeWhile { it <= d("2027-01-31") }
        .map { CalendarDay(it, it.dayOfWeek.value <= 5 && it !in holidays) }
        .toList()

    val assignments = listOf(
        Assignment(EWA, "PRJ-1", d("2026-11-01"), null),                // cały grudzień
        Assignment(FILIP, "PRJ-1", d("2026-12-01"), d("2026-12-18")),   // dwa projekty naraz od 10.12 = cały grudzień, raz
        Assignment(FILIP, "PRJ-2", d("2026-12-10"), null),
        Assignment(GOSIA, "PRJ-2", d("2026-12-07"), d("2026-12-18")),   // 2 tygodnie = 10 dni
        Assignment(HENRYK, "PRJ-3", d("2026-10-01"), null),
        Assignment(IGOR, "PRJ-3", d("2026-10-01"), null),
        Assignment(JULIA, "PRJ-4", d("2026-12-14"), null),              // dołącza w połowie miesiąca
        Assignment(KAMIL, "PRJ-4", d("2026-11-01"), d("2026-12-04")),   // kończy 4.12
        Assignment(LENA, "PRJ-5", d("2026-09-01"), null),               // bez auta
        Assignment(MAREK, "PRJ-5", d("2026-12-24"), d("2026-12-27")),   // tylko święta i weekend = 0 dni roboczych
        Assignment(NATALIA, "PRJ-5", d("2027-01-04"), null),            // zaczyna w styczniu
    )

    val carChanges = listOf(
        CarStatusChange(EWA, d("2026-11-01"), CarCode.COMPANY_CAR, "WE 101AA"),
        CarStatusChange(FILIP, d("2026-01-01"), CarCode.OWN_CAR, "KR 55501"),
        CarStatusChange(GOSIA, d("2026-12-01"), CarCode.COMPANY_CAR, "WE 102AA"),
        CarStatusChange(HENRYK, d("2026-06-01"), CarCode.COMPANY_CAR, "WE 103AA"),
        CarStatusChange(HENRYK, d("2026-12-11"), CarCode.NONE, null),               // oddaje auto Igorowi
        CarStatusChange(IGOR, d("2026-03-01"), CarCode.OWN_CAR, "GD 55502"),
        CarStatusChange(IGOR, d("2026-12-11"), CarCode.COMPANY_CAR, "WE 103AA"),    // przejmuje auto Henryka
        CarStatusChange(JULIA, d("2026-12-14"), CarCode.COMPANY_CAR, "WE 104AA"),
        CarStatusChange(KAMIL, d("2026-06-01"), CarCode.COMPANY_CAR, "WE 105AA"),
        CarStatusChange(KAMIL, d("2026-12-05"), CarCode.NONE, null),
        CarStatusChange(NATALIA, d("2027-01-04"), CarCode.COMPANY_CAR, "WE 105AA"),
    )

    val rates = listOf(
        CarRate(CarCode.OWN_CAR, d("2026-01-01"), d("2026-11-30"), BigDecimal("5.00")),
        CarRate(CarCode.OWN_CAR, d("2026-12-01"), null, BigDecimal("6.00")),
        CarRate(CarCode.COMPANY_CAR, d("2026-01-01"), d("2026-12-15"), BigDecimal("-3.00")),
        CarRate(CarCode.COMPANY_CAR, d("2026-12-16"), null, BigDecimal("-4.00")),
    )

    fun input(month: YearMonth = DECEMBER, workingDaysOnly: Boolean = true) =
        CarBonusInput(month, calendar, assignments, CarStatusPeriod.fromChanges(carChanges), rates, workingDaysOnly)

    private fun d(text: String): LocalDate = LocalDate.parse(text)
}
