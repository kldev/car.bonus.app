package pl.ambit.calculations.application.staff

import jakarta.enterprise.context.ApplicationScoped
import jakarta.transaction.Transactional
import java.time.Clock
import java.time.LocalDate
import pl.ambit.calculations.application.carstatus.ensureEmployeeExists
import pl.ambit.calculations.application.port.Assignments
import pl.ambit.calculations.application.port.Employees
import pl.ambit.calculations.application.port.PayrollMonths
import pl.ambit.calculations.application.port.Projects
import pl.ambit.calculations.domain.NotFoundException
import pl.ambit.calculations.domain.Problem
import pl.ambit.calculations.domain.carbonus.Assignment
import pl.ambit.calculations.domain.staff.AssignmentPolicy
import pl.ambit.calculations.domain.staff.EmployeePolicy
import pl.ambit.calculations.domain.staff.ProjectPolicy
import pl.ambit.calculations.infrastructure.CurrentPerson

// --- pracownicy ---

@ApplicationScoped
class EmployeeHandlers(private val employees: Employees) {

    /** Zwraca id nowego pracownika. */
    @Transactional
    fun create(fullName: String?): Int = employees.create(EmployeePolicy.validateName(fullName))

    @Transactional
    fun rename(employeeId: Int, fullName: String?) {
        val name = EmployeePolicy.validateName(fullName)
        if (!employees.rename(employeeId, name)) throw employeeNotFound(employeeId)
    }

    /** Tylko pracownik bez historii (przypisania, stany auta, wyniki). */
    @Transactional
    fun delete(employeeId: Int) {
        ensureEmployeeExists(employees, employeeId)
        EmployeePolicy.ensureDeletable(employeeId, employees.isUsed(employeeId))
        employees.delete(employeeId)
    }
}

// --- projekty ---

@ApplicationScoped
class ProjectHandlers(
    private val projects: Projects,
    private val person: CurrentPerson,
    private val clock: Clock,
) {
    /** Zwraca kod nowego projektu (wielkimi literami). */
    @Transactional
    fun create(code: String?, name: String?): String {
        val project = ProjectPolicy.validate(code, name)
        ProjectPolicy.ensureNew(project.code, projects.exists(project.code))
        projects.create(project, person.login, clock.instant())
        return project.code
    }

    @Transactional
    fun rename(code: String, name: String?) {
        val newName = ProjectPolicy.validateName(name)
        val normalized = ProjectPolicy.normalizeCode(code)
        if (!projects.rename(normalized, newName)) throw projectNotFound(normalized)
    }

    /** Tylko projekt bez przypisań. */
    @Transactional
    fun delete(code: String) {
        val normalized = ProjectPolicy.normalizeCode(code)
        if (!projects.exists(normalized)) throw projectNotFound(normalized)
        ProjectPolicy.ensureDeletable(normalized, projects.isUsed(normalized))
        projects.delete(normalized)
    }
}

// --- przypisania ---

data class AssignmentCommand(val employeeId: Int?, val projectCode: String?, val startDate: LocalDate?, val endDate: LocalDate?)

/**
 * Przypisania pracowników do projektów. Każda zmiana sprawdza zamknięte miesiące pod blokadą wierszy
 * hr.payroll_month (UPDLOCK, HOLDLOCK) - zamknięcie miesiąca i zmiana przypisania nie przejdą obok siebie,
 * tak jak przy zmianie stanu auta.
 */
@ApplicationScoped
class AssignmentHandlers(
    private val assignments: Assignments,
    private val employees: Employees,
    private val projects: Projects,
    private val months: PayrollMonths,
) {
    /** Zwraca id nowego przypisania. */
    @Transactional
    fun create(command: AssignmentCommand): Int {
        val assignment = validated(command)
        AssignmentPolicy.ensureNoOverlap(assignment, assignments.of(assignment.employeeId, assignment.projectCode))
        ensureMonthsOpen("Przypisanie", before = null, after = assignment)
        return assignments.create(assignment)
    }

    @Transactional
    fun update(id: Int, command: AssignmentCommand) {
        val current = assignments.lock(id) ?: throw assignmentNotFound(id)
        val assignment = validated(command)
        val others = assignments.of(assignment.employeeId, assignment.projectCode).filter { it.id != id }
        AssignmentPolicy.ensureNoOverlap(assignment, others)
        // zmiana nie może ani zabrać, ani dodać dni w zamkniętym miesiącu
        ensureMonthsOpen("Zmiana przypisania", before = current.assignment, after = assignment)
        assignments.update(id, assignment)
    }

    @Transactional
    fun delete(id: Int) {
        val current = assignments.lock(id) ?: throw assignmentNotFound(id)
        ensureMonthsOpen("Usunięcie przypisania", before = current.assignment, after = null)
        assignments.delete(id)
    }

    private fun validated(command: AssignmentCommand): Assignment {
        val assignment = AssignmentPolicy.validate(command.employeeId, command.projectCode, command.startDate, command.endDate)
        ensureEmployeeExists(employees, assignment.employeeId)
        if (!projects.exists(assignment.projectCode)) throw projectNotFound(assignment.projectCode, "#/projectCode")
        return assignment
    }

    private fun ensureMonthsOpen(action: String, before: Assignment?, after: Assignment?) {
        val closed = months.lockClosedFrom(AssignmentPolicy.firstMonth(before, after))
        AssignmentPolicy.ensureMonthsOpen(closed, action, before, after)
    }
}

private fun employeeNotFound(employeeId: Int) = NotFoundException(Problem("employee.not_found", "#/employeeId", "Brak pracownika $employeeId."))

private fun projectNotFound(code: String, pointer: String? = null) = NotFoundException(Problem("project.not_found", pointer, "Brak projektu $code."))

private fun assignmentNotFound(id: Int) = NotFoundException(Problem("assignment.not_found", null, "Brak przypisania $id."))
