package pl.ambit.calculations.domain.carbonus

import java.time.LocalDate
import java.time.YearMonth
import pl.ambit.calculations.domain.MissingConfigurationException
import pl.ambit.calculations.domain.Problem

/**
 * Bonus / potrącenie za auto za jeden miesiąc. Okresy (przypisania, stany auta, stawki) rozwijamy na dni
 * i każdą regułę liczymy dla jednego dnia - trzy kroki, każdy do sprawdzenia osobno:
 *
 * 1. [projectDays] - dni na projekcie: dzień z przypisaniem (end_date null = bez końca), przy workingDaysOnly
 *    tylko dni robocze z kalendarza; kilka przypisań tego samego dnia = jeden dzień.
 * 2. [carDays] - stan auta tego dnia z okresów; dzień przed pierwszą zmianą = NONE.
 * 3. [bonusDays] - kwota ze stawki obowiązującej TEGO dnia; NONE = 0; brak stawki = null (nie zero).
 *
 * [calculate] składa kroki, odmawia przy braku kalendarza albo stawki i sumuje wynik pracownika.
 * Nic nie zapisuje - zapis, blokada i zamknięcie miesiąca są w warstwie aplikacji.
 */
object CarBonusCalculator {

    fun projectDays(
        month: YearMonth,
        calendar: List<CalendarDay>,
        assignments: List<Assignment>,
        workingDaysOnly: Boolean,
    ): List<ProjectDay> {
        val days = calendar
            .filter { YearMonth.from(it.date) == month && (!workingDaysOnly || it.isWorkingDay) }
            .map { it.date }
            .distinct()
            .sorted()
        return assignments
            .groupBy { it.employeeId }
            .toSortedMap()
            .flatMap { (employeeId, ofEmployee) ->
                days.filter { day -> ofEmployee.any { it.covers(day) } }.map { ProjectDay(employeeId, it) }
            }
    }

    fun carDays(projectDays: List<ProjectDay>, periods: List<CarStatusPeriod>): List<CarDay> {
        val byEmployee = periods.groupBy { it.employeeId }
        return projectDays.map { day ->
            val matching = byEmployee[day.employeeId].orEmpty().filter { it.covers(day.date) }
            // okresy z widoku (LEAD) nie mogą się nakładać: jedna zmiana na pracownika i dzień
            check(matching.size <= 1) { "Overlapping car status periods for employee ${day.employeeId} on ${day.date}" }
            CarDay(day.employeeId, day.date, matching.singleOrNull()?.carCode ?: CarCode.NONE)
        }
    }

    fun bonusDays(carDays: List<CarDay>, rates: List<CarRate>): List<CarBonusDay> {
        val byCode = rates.groupBy { it.rateCode }
        return carDays.map { day ->
            val amount = when (day.carCode) {
                CarCode.NONE -> ZERO_EUR
                CarCode.OWN_CAR, CarCode.COMPANY_CAR -> rateOn(byCode[day.carCode].orEmpty(), day)?.amountEur?.money()
            }
            CarBonusDay(day.employeeId, day.date, day.carCode, amount)
        }
    }

    /** Podgląd dzień po dniu bez zapisu i bez odmowy przy braku stawki (amountEur null) - odpowiedź na "czemu tyle". */
    fun preview(input: CarBonusInput): List<CarBonusDay> {
        val projectDays = projectDays(input.month, input.calendar, input.assignments, input.workingDaysOnly)
        return bonusDays(carDays(projectDays, input.carStatusPeriods), input.rates)
    }

    fun calculate(input: CarBonusInput): CarBonusResult {
        ensureCalendarCoversMonth(input.month, input.calendar)

        val days = preview(input)
        val missing = days.filter { it.amountEur == null }
        if (missing.isNotEmpty()) {
            throw MissingConfigurationException(
                missing.groupBy { it.carCode }.map { (code, ofCode) ->
                    val first = ofCode.minOf { it.date }
                    Problem("car_bonus.rate_missing", null, "Brak stawki $code na dzień $first.")
                },
            )
        }

        val employees = days.groupBy { it.employeeId }.toSortedMap().map { (employeeId, ofEmployee) ->
            summarize(input.month, employeeId, ofEmployee.sortedBy { it.date })
        }
        return CarBonusResult(input.month, employees)
    }

    private fun summarize(month: YearMonth, employeeId: Int, days: List<CarBonusDay>): CarBonusMonth {
        val amounts = days.map { CarBonusDayAmount(it.date, it.carCode, checkNotNull(it.amountEur) { "missing rate checked above" }) }
        val bonus = amounts.filter { it.amountEur.signum() > 0 }.fold(ZERO_EUR) { acc, d -> acc + d.amountEur }
        val deduction = amounts.filter { it.amountEur.signum() < 0 }.fold(ZERO_EUR) { acc, d -> acc - d.amountEur }
        return CarBonusMonth(
            month = month,
            employeeId = employeeId,
            projectDays = amounts.size,
            ownCarDays = amounts.count { it.carCode == CarCode.OWN_CAR },
            companyCarDays = amounts.count { it.carCode == CarCode.COMPANY_CAR },
            noCarDays = amounts.count { it.carCode == CarCode.NONE },
            bonusEur = bonus,
            deductionEur = deduction,
            totalEur = bonus - deduction,
            days = amounts,
        )
    }

    /** Dwie stawki tego samego kodu na jeden dzień to błąd konfiguracji, nie wybór pierwszej z brzegu. */
    private fun rateOn(rates: List<CarRate>, day: CarDay): CarRate? {
        val matching = rates.filter { it.covers(day.date) }
        if (matching.size > 1) {
            throw MissingConfigurationException(
                listOf(Problem("car_bonus.rate_ambiguous", null, "Kilka stawek ${day.carCode} na dzień ${day.date}.")),
            )
        }
        return matching.singleOrNull()
    }

    private fun ensureCalendarCoversMonth(month: YearMonth, calendar: List<CalendarDay>) {
        val known = calendar.mapTo(HashSet()) { it.date }
        val firstMissing = generateSequence(month.atDay(1)) { it.plusDays(1) }
            .takeWhile { !it.isAfter(month.atEndOfMonth()) }
            .firstOrNull { it !in known }
        if (firstMissing != null) {
            throw MissingConfigurationException(
                listOf(Problem("car_bonus.calendar_missing", null, "Brak dnia $firstMissing w kalendarzu - uzupełnij dbo.calendar.")),
            )
        }
    }
}

/** Dowolny dzień miesiąca → miesiąc (jak DATEFROMPARTS(YEAR, MONTH, 1) w procedurze). */
fun LocalDate.payrollMonth(): YearMonth = YearMonth.from(this)
