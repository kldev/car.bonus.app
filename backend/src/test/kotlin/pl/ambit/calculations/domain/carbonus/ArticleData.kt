package pl.ambit.calculations.domain.carbonus

import java.math.BigDecimal
import java.time.LocalDate
import java.time.YearMonth

/** Dane testowe z artykułu (te same co db/demo V900-V903). Anna = 1, Bartek = 2, Celina = 3, Darek = 4. */
object ArticleData {
    const val ANNA = 1
    const val BARTEK = 2
    const val CELINA = 3
    const val DAREK = 4

    val NOVEMBER: YearMonth = YearMonth.of(2026, 11)
    val DECEMBER: YearMonth = YearMonth.of(2026, 12)

    private val holidays = setOf(
        LocalDate.of(2026, 11, 1), LocalDate.of(2026, 11, 11),
        LocalDate.of(2026, 12, 24), LocalDate.of(2026, 12, 25), LocalDate.of(2026, 12, 26),
    )

    /** Pon.-pt. robocze, poza świętami; jak dbo.calendar dla jesieni 2026. */
    val calendar: List<CalendarDay> = generateSequence(LocalDate.of(2026, 9, 1)) { it.plusDays(1) }
        .takeWhile { it <= LocalDate.of(2026, 12, 31) }
        .map { CalendarDay(it, it.dayOfWeek.value <= 5 && it !in holidays) }
        .toList()

    val assignments = listOf(
        Assignment(ANNA, "PRJ-A", d("2026-10-01"), null),
        Assignment(BARTEK, "PRJ-B", d("2026-11-01"), d("2026-11-20")),
        Assignment(BARTEK, "PRJ-C", d("2026-11-10"), null),
        Assignment(CELINA, "PRJ-B", d("2026-11-09"), d("2026-11-13")),
        Assignment(DAREK, "PRJ-A", d("2026-09-01"), d("2026-10-31")),
    )

    val carChanges = listOf(
        CarStatusChange(ANNA, d("2026-01-01"), CarCode.OWN_CAR, "WX 11111"),
        CarStatusChange(BARTEK, d("2026-01-01"), CarCode.OWN_CAR, "KR 22222"),
        CarStatusChange(BARTEK, d("2026-11-16"), CarCode.COMPANY_CAR, "WE 900AA"),
        CarStatusChange(DAREK, d("2026-01-01"), CarCode.OWN_CAR, "GD 44444"),
    )

    val rates = listOf(
        CarRate(CarCode.OWN_CAR, d("2026-01-01"), d("2026-11-30"), BigDecimal("5.00")),
        CarRate(CarCode.OWN_CAR, d("2026-12-01"), null, BigDecimal("6.00")),
        CarRate(CarCode.COMPANY_CAR, d("2026-01-01"), null, BigDecimal("-3.00")),
    )

    fun input(
        month: YearMonth,
        changes: List<CarStatusChange> = carChanges,
        rates: List<CarRate> = this.rates,
        assignments: List<Assignment> = this.assignments,
        calendar: List<CalendarDay> = this.calendar,
        workingDaysOnly: Boolean = true,
    ) = CarBonusInput(month, calendar, assignments, CarStatusPeriod.fromChanges(changes), rates, workingDaysOnly)

    fun d(text: String): LocalDate = LocalDate.parse(text)

    fun eur(text: String) = BigDecimal(text)
}
