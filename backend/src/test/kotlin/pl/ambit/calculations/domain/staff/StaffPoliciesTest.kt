package pl.ambit.calculations.domain.staff

import java.time.LocalDate
import java.time.YearMonth
import org.junit.jupiter.api.Assertions.assertEquals
import org.junit.jupiter.api.Test
import org.junit.jupiter.api.assertDoesNotThrow
import org.junit.jupiter.api.assertThrows
import pl.ambit.calculations.domain.ConflictException
import pl.ambit.calculations.domain.InvalidDataException
import pl.ambit.calculations.domain.carbonus.Assignment

class StaffPoliciesTest {
    private fun d(text: String) = LocalDate.parse(text)

    private fun assignment(start: String, end: String?, employeeId: Int = 1, project: String = "PRJ-A") =
        Assignment(employeeId, project, d(start), end?.let(::d))

    @Test
    fun `imie i nazwisko jest przyciete, puste i za dlugie sa odrzucane`() {
        assertEquals("Ewa Nowak", EmployeePolicy.validateName("  Ewa Nowak "))
        assertEquals("employee.name_required", assertThrows<InvalidDataException> { EmployeePolicy.validateName("   ") }.problems.single().code)
        assertEquals("employee.name_too_long", assertThrows<InvalidDataException> { EmployeePolicy.validateName("x".repeat(201)) }.problems.single().code)
    }

    @Test
    fun `kod projektu wielkimi literami, zly kod i brak nazwy zgloszone naraz`() {
        assertEquals(Project("PRJ-X1", "Nowy"), ProjectPolicy.validate(" prj-x1 ", " Nowy "))
        val e = assertThrows<InvalidDataException> { ProjectPolicy.validate("P_1", "") }
        assertEquals(listOf("project.code_invalid", "project.name_required"), e.problems.map { it.code })
        assertEquals(listOf("#/code", "#/name"), e.problems.map { it.pointer })
    }

    @Test
    fun `przypisanie wymaga pracownika, projektu i poczatku, koniec nie przed poczatkiem`() {
        val missing = assertThrows<InvalidDataException> { AssignmentPolicy.validate(null, " ", null, null) }
        assertEquals(listOf("assignment.employee_required", "assignment.project_required", "assignment.start_required"), missing.problems.map { it.code })

        val reversed = assertThrows<InvalidDataException> { AssignmentPolicy.validate(1, "PRJ-A", d("2026-11-10"), d("2026-11-09")) }
        assertEquals("assignment.end_before_start", reversed.problems.single().code)

        assertEquals(assignment("2026-11-10", "2026-11-10", project = "PRJ-B"), AssignmentPolicy.validate(1, "prj-b", d("2026-11-10"), d("2026-11-10")))
    }

    @Test
    fun `przypisanie bez konca dotyka kazdego zamknietego miesiaca od poczatku`() {
        val closed = listOf(YearMonth.of(2026, 11), YearMonth.of(2027, 3))
        val e = assertThrows<ConflictException> { AssignmentPolicy.ensureMonthsOpen(closed, "Przypisanie", null, assignment("2026-12-01", null)) }
        assertEquals("Przypisanie dotyka zamkniętego miesiąca 2027-03 - najpierw ponowne otwarcie miesiąca.", e.problems.single().detail)
    }

    @Test
    fun `okres miedzy zamknietymi miesiacami przechodzi`() {
        val closed = listOf(YearMonth.of(2026, 11), YearMonth.of(2027, 3))
        assertDoesNotThrow { AssignmentPolicy.ensureMonthsOpen(closed, "Przypisanie", null, assignment("2026-12-01", "2027-02-28")) }
    }

    @Test
    fun `zakonczenie przypisania bez konca po zamknietym miesiacu przechodzi`() {
        val closed = listOf(YearMonth.of(2026, 11))
        val open = assignment("2026-10-01", null)
        assertDoesNotThrow { AssignmentPolicy.ensureMonthsOpen(closed, "Zmiana przypisania", open, assignment("2026-10-01", "2026-12-15")) }
        // koniec w środku zamkniętego miesiąca zabiera z niego dni
        val e = assertThrows<ConflictException> {
            AssignmentPolicy.ensureMonthsOpen(closed, "Zmiana przypisania", open, assignment("2026-10-01", "2026-11-15"))
        }
        assertEquals("Zmiana przypisania dotyka zamkniętego miesiąca 2026-11 - najpierw ponowne otwarcie miesiąca.", e.problems.single().detail)
    }

    @Test
    fun `przeniesienie na inny projekt w zamknietym miesiacu jest odrzucane`() {
        val closed = listOf(YearMonth.of(2026, 11))
        assertThrows<ConflictException> {
            AssignmentPolicy.ensureMonthsOpen(closed, "Zmiana przypisania", assignment("2026-11-01", null), assignment("2026-11-01", null, project = "PRJ-B"))
        }
    }

    @Test
    fun `zmiana sprawdza stary i nowy okres`() {
        val closed = listOf(YearMonth.of(2026, 11))
        val old = assignment("2026-11-20", "2026-12-31")
        val moved = assignment("2026-12-01", "2026-12-31")
        // nowy okres omija listopad, ale stary w nim był: zmiana zabrałaby dni z zamkniętego miesiąca
        val e = assertThrows<ConflictException> { AssignmentPolicy.ensureMonthsOpen(closed, "Zmiana przypisania", old, moved) }
        assertEquals("assignment.closed_month", e.problems.single().code)
        assertEquals(YearMonth.of(2026, 11), AssignmentPolicy.firstMonth(old, moved))
    }

    @Test
    fun `nakladajace sie okresy tego samego pracownika na tym samym projekcie sa odrzucane`() {
        val existing = listOf(StoredAssignment(7, assignment("2026-11-01", "2026-11-20")))
        val e = assertThrows<ConflictException> { AssignmentPolicy.ensureNoOverlap(assignment("2026-11-20", null), existing) }
        assertEquals("assignment.overlap", e.problems.single().code)

        assertDoesNotThrow { AssignmentPolicy.ensureNoOverlap(assignment("2026-11-21", null), existing) }
        assertDoesNotThrow { AssignmentPolicy.ensureNoOverlap(assignment("2026-11-10", null, project = "PRJ-B"), existing) }
        assertDoesNotThrow { AssignmentPolicy.ensureNoOverlap(assignment("2026-11-10", null, employeeId = 2), existing) }
    }
}
