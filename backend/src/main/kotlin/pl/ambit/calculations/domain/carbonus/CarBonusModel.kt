package pl.ambit.calculations.domain.carbonus

import java.math.BigDecimal
import java.math.RoundingMode
import java.time.LocalDate
import java.time.YearMonth

/** Stan auta pracownika; w bazie jako tekst (hr.car_status_changes.car_code). */
enum class CarCode { COMPANY_CAR, OWN_CAR, NONE }

internal const val MONEY_SCALE = 2
internal val ZERO_EUR: BigDecimal = BigDecimal.ZERO.setScale(MONEY_SCALE)

/** Dzień z dbo.calendar. */
data class CalendarDay(val date: LocalDate, val isWorkingDay: Boolean)

/** Przypisanie do projektu (hr.assignments); daty włącznie, [endDate] null = bez końca. */
data class Assignment(val employeeId: Int, val projectCode: String, val startDate: LocalDate, val endDate: LocalDate?) {
    init {
        require(endDate == null || !endDate.isBefore(startDate)) { "Assignment ends ($endDate) before it starts ($startDate)" }
    }

    fun covers(day: LocalDate) = !day.isBefore(startDate) && (endDate == null || !day.isAfter(endDate))
}

/** Zmiana stanu auta "od dnia", bez daty końca (hr.car_status_changes). */
data class CarStatusChange(val employeeId: Int, val effectiveFrom: LocalDate, val carCode: CarCode, val plateNo: String?)

/** Okres stanu auta (widok hr.car_status_periods); daty włącznie, [validTo] null = bez końca. */
data class CarStatusPeriod(
    val employeeId: Int,
    val carCode: CarCode,
    val plateNo: String?,
    val validFrom: LocalDate,
    val validTo: LocalDate?,
) {
    fun covers(day: LocalDate) = !day.isBefore(validFrom) && (validTo == null || !day.isAfter(validTo))

    companion object {
        /** To samo co widok hr.car_status_periods (LEAD): koniec = dzień przed następną zmianą pracownika. */
        fun fromChanges(changes: List<CarStatusChange>): List<CarStatusPeriod> =
            changes.groupBy { it.employeeId }.toSortedMap().flatMap { (_, ofEmployee) ->
                val sorted = ofEmployee.sortedBy { it.effectiveFrom }
                sorted.mapIndexed { i, change ->
                    CarStatusPeriod(
                        employeeId = change.employeeId,
                        carCode = change.carCode,
                        plateNo = change.plateNo,
                        validFrom = change.effectiveFrom,
                        validTo = sorted.getOrNull(i + 1)?.effectiveFrom?.minusDays(1),
                    )
                }
            }
    }
}

/** Stawka z okresem obowiązywania (hr.car_rates); dodatnia = bonus, ujemna = potrącenie. */
data class CarRate(val rateCode: CarCode, val validFrom: LocalDate, val validTo: LocalDate?, val amountEur: BigDecimal) {
    init {
        require(rateCode != CarCode.NONE) { "NONE has no rate, it is always 0" }
        require(validTo == null || !validTo.isBefore(validFrom)) { "Rate $rateCode ends ($validTo) before it starts ($validFrom)" }
        require(amountEur.scale() <= MONEY_SCALE) { "Rate amount $amountEur has more than $MONEY_SCALE decimal places" }
    }

    fun covers(day: LocalDate) = !day.isBefore(validFrom) && (validTo == null || !day.isAfter(validTo))
}

/** Wszystko, czego potrzebuje wyliczenie jednego miesiąca. Aplikacja ładuje to z bazy (już ewentualnie dla jednego pracownika). */
data class CarBonusInput(
    val month: YearMonth,
    val calendar: List<CalendarDay>,
    val assignments: List<Assignment>,
    val carStatusPeriods: List<CarStatusPeriod>,
    val rates: List<CarRate>,
    val workingDaysOnly: Boolean = true,
)

/** Krok 1: pracownik był tego dnia na projekcie. */
data class ProjectDay(val employeeId: Int, val date: LocalDate)

/** Krok 2: stan auta w dniu na projekcie. */
data class CarDay(val employeeId: Int, val date: LocalDate, val carCode: CarCode)

/** Krok 3: kwota dnia; [amountEur] null = brak stawki (podgląd pokazuje, wyliczenie odmawia). */
data class CarBonusDay(val employeeId: Int, val date: LocalDate, val carCode: CarCode, val amountEur: BigDecimal?)

/** Policzony dzień zapisywany do hr.car_bonus_day. */
data class CarBonusDayAmount(val date: LocalDate, val carCode: CarCode, val amountEur: BigDecimal)

/** Wynik pracownika za miesiąc (hr.car_bonus_month) z dniami, z których powstał. */
data class CarBonusMonth(
    val month: YearMonth,
    val employeeId: Int,
    val projectDays: Int,
    val ownCarDays: Int,
    val companyCarDays: Int,
    val noCarDays: Int,
    val bonusEur: BigDecimal,
    val deductionEur: BigDecimal,
    val totalEur: BigDecimal,
    val days: List<CarBonusDayAmount>,
)

/** Wynik miesiąca: jeden wiersz na pracownika, który miał choć jeden dzień na projekcie. */
data class CarBonusResult(val month: YearMonth, val employees: List<CarBonusMonth>) {
    val totalEur: BigDecimal get() = employees.fold(ZERO_EUR) { acc, e -> acc + e.totalEur }
}

internal fun BigDecimal.money(): BigDecimal = setScale(MONEY_SCALE, RoundingMode.UNNECESSARY)
