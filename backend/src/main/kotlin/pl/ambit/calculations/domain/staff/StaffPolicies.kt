package pl.ambit.calculations.domain.staff

import java.time.LocalDate
import java.time.YearMonth
import pl.ambit.calculations.domain.ConflictException
import pl.ambit.calculations.domain.InvalidDataException
import pl.ambit.calculations.domain.Problem
import pl.ambit.calculations.domain.carbonus.Assignment
import pl.ambit.calculations.domain.carbonus.payrollMonth

/** Pracownik: imię i nazwisko przycięte, niepuste, do 200 znaków. */
object EmployeePolicy {
    const val NAME_MAX_LENGTH = 200

    fun validateName(fullName: String?): String {
        val name = fullName?.trim().orEmpty()
        val problem = when {
            name.isEmpty() -> Problem("employee.name_required", "#/fullName", "Podaj imię i nazwisko.")
            name.length > NAME_MAX_LENGTH -> Problem("employee.name_too_long", "#/fullName", "Imię i nazwisko ma najwyżej $NAME_MAX_LENGTH znaków.")
            else -> return name
        }
        throw InvalidDataException(listOf(problem))
    }

    /** Usunąć można tylko pracownika bez historii: przypisania, stany auta i wyniki zostają przy nim. */
    fun ensureDeletable(employeeId: Int, used: Boolean) {
        if (used) {
            throw ConflictException(
                Problem(
                    "employee.in_use",
                    null,
                    "Pracownik $employeeId ma przypisania, stany auta albo wyniki - nie można go usunąć.",
                ),
            )
        }
    }
}

data class Project(val code: String, val name: String)

/** Projekt: kod nadaje człowiek (wielkie litery, cyfry, myślnik, 2-20 znaków), nazwa jak u pracownika. */
object ProjectPolicy {
    const val CODE_MAX_LENGTH = 20
    const val NAME_MAX_LENGTH = 200
    private val codePattern = Regex("[A-Z0-9-]{2,$CODE_MAX_LENGTH}")

    /** Kod z adresu albo żądania: przycięty i wielkimi literami ("prj-a" = "PRJ-A"). */
    fun normalizeCode(code: String?): String = code?.trim()?.uppercase().orEmpty()

    fun validate(code: String?, name: String?): Project {
        val normalized = normalizeCode(code)
        val problems = buildList {
            if (!codePattern.matches(normalized)) {
                add(
                    Problem(
                        "project.code_invalid",
                        "#/code",
                        "Kod projektu: 2-$CODE_MAX_LENGTH znaków, litery A-Z, cyfry i myślnik (np. PRJ-A).",
                    ),
                )
            }
            nameProblem(name)?.let(::add)
        }
        if (problems.isNotEmpty()) throw InvalidDataException(problems)
        return Project(normalized, requireNotNull(name).trim())
    }

    fun validateName(name: String?): String {
        nameProblem(name)?.let { throw InvalidDataException(listOf(it)) }
        return requireNotNull(name).trim()
    }

    fun ensureNew(code: String, exists: Boolean) {
        if (exists) throw ConflictException(Problem("project.exists", "#/code", "Projekt $code już istnieje."))
    }

    fun ensureDeletable(code: String, used: Boolean) {
        if (used) {
            throw ConflictException(Problem("project.in_use", null, "Projekt $code ma przypisania - najpierw je usuń."))
        }
    }

    private fun nameProblem(name: String?): Problem? {
        val trimmed = name?.trim().orEmpty()
        return when {
            trimmed.isEmpty() -> Problem("project.name_required", "#/name", "Podaj nazwę projektu.")
            trimmed.length > NAME_MAX_LENGTH -> Problem("project.name_too_long", "#/name", "Nazwa projektu ma najwyżej $NAME_MAX_LENGTH znaków.")
            else -> null
        }
    }
}

/** Przypisanie zapisane w bazie: [id] + dane używane przez wyliczenie. */
data class StoredAssignment(val id: Int, val assignment: Assignment)

/**
 * Przypisanie pracownika do projektu, daty włącznie, brak końca = bez końca.
 * Przypisanie decyduje o dniach na projekcie, więc nie może zmienić zamkniętego (wypłaconego) miesiąca.
 * Liczy się zmiana dni w tym miesiącu, nie samo dotknięcie: zakończenie przypisania bez końca po zamkniętym
 * miesiącu przechodzi, a skrócenie, które zabiera z niego dni - nie. Sprawdzenie pod blokadą wierszy miesięcy.
 */
object AssignmentPolicy {

    fun validate(employeeId: Int?, projectCode: String?, startDate: LocalDate?, endDate: LocalDate?): Assignment {
        val code = ProjectPolicy.normalizeCode(projectCode)
        val problems = buildList {
            if (employeeId == null || employeeId <= 0) add(Problem("assignment.employee_required", "#/employeeId", "Wybierz pracownika."))
            if (code.isEmpty()) add(Problem("assignment.project_required", "#/projectCode", "Wybierz projekt."))
            if (startDate == null) add(Problem("assignment.start_required", "#/startDate", "Podaj dzień rozpoczęcia."))
            if (startDate != null && endDate != null && endDate < startDate) {
                add(Problem("assignment.end_before_start", "#/endDate", "Koniec ($endDate) jest przed początkiem ($startDate)."))
            }
        }
        if (problems.isNotEmpty()) throw InvalidDataException(problems)
        return Assignment(requireNotNull(employeeId), code, requireNotNull(startDate), endDate)
    }

    /** Pierwszy miesiąc, którego dotyka stary albo nowy okres - od niego trzeba sprawdzić zamknięte miesiące. */
    fun firstMonth(before: Assignment?, after: Assignment?): YearMonth =
        listOfNotNull(before, after).minOf { it.startDate.payrollMonth() }

    /**
     * [before] - przypisanie przed zmianą (null = nowe), [after] - po zmianie (null = usunięte).
     * [closedMonths] - zamknięte miesiące od [firstMonth]. Odmowa, gdy w którymś z nich zmieniają się dni
     * (inny pracownik, projekt albo zakres dni w miesiącu). [action] trafia do komunikatu.
     */
    fun ensureMonthsOpen(closedMonths: Collection<YearMonth>, action: String, before: Assignment?, after: Assignment?) {
        val touched = closedMonths.sorted().firstOrNull { month -> before.daysIn(month) != after.daysIn(month) } ?: return
        throw ConflictException(
            Problem(
                "assignment.closed_month",
                "#/startDate",
                "$action dotyka zamkniętego miesiąca $touched - najpierw ponowne otwarcie miesiąca.",
            ),
        )
    }

    /** To samo przypisanie (pracownik + projekt) nie może mieć dwóch okresów, które na siebie zachodzą. */
    fun ensureNoOverlap(assignment: Assignment, others: Collection<StoredAssignment>) {
        val clash = others.firstOrNull { it.assignment.overlaps(assignment) } ?: return
        val end = clash.assignment.endDate?.toString() ?: "bez końca"
        throw ConflictException(
            Problem(
                "assignment.overlap",
                "#/startDate",
                "Pracownik ${assignment.employeeId} ma już ${assignment.projectCode} od ${clash.assignment.startDate} do $end (przypisanie ${clash.id}).",
            ),
        )
    }

    /** Dni przypisania w miesiącu: kto, projekt i zakres przycięty do miesiąca; null = brak dni w tym miesiącu. */
    private fun Assignment?.daysIn(month: YearMonth): Triple<Int, String, ClosedRange<LocalDate>>? {
        if (this == null) return null
        val from = maxOf(startDate, month.atDay(1))
        val to = minOf(endDate ?: LocalDate.MAX, month.atEndOfMonth())
        return if (from > to) null else Triple(employeeId, projectCode, from..to)
    }

    private fun Assignment.overlaps(other: Assignment): Boolean =
        employeeId == other.employeeId && projectCode == other.projectCode &&
            startDate <= (other.endDate ?: LocalDate.MAX) && other.startDate <= (endDate ?: LocalDate.MAX)
}
