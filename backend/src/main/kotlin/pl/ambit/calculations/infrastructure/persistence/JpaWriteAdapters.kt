package pl.ambit.calculations.infrastructure.persistence

import jakarta.enterprise.context.ApplicationScoped
import jakarta.persistence.EntityManager
import jakarta.persistence.LockModeType
import java.math.BigDecimal
import java.time.Instant
import java.time.LocalDate
import java.time.YearMonth
import pl.ambit.calculations.application.port.Assignments
import pl.ambit.calculations.application.port.CarBonusInputs
import pl.ambit.calculations.application.port.CarBonusResults
import pl.ambit.calculations.application.port.CarStatusChanges
import pl.ambit.calculations.application.port.Employees
import pl.ambit.calculations.application.port.MonthSummary
import pl.ambit.calculations.application.port.PayrollMonthAction
import pl.ambit.calculations.application.port.PayrollMonths
import pl.ambit.calculations.application.port.Projects
import pl.ambit.calculations.domain.carbonus.Assignment
import pl.ambit.calculations.domain.carbonus.CalendarDay
import pl.ambit.calculations.domain.carbonus.CarBonusInput
import pl.ambit.calculations.domain.carbonus.CarBonusResult
import pl.ambit.calculations.domain.carbonus.CarRate
import pl.ambit.calculations.domain.carbonus.CarStatusChange
import pl.ambit.calculations.domain.carbonus.CarStatusPeriod
import pl.ambit.calculations.domain.payroll.PayrollMonth
import pl.ambit.calculations.domain.staff.Project
import pl.ambit.calculations.domain.staff.StoredAssignment
import pl.ambit.calculations.infrastructure.fromUtcColumn
import pl.ambit.calculations.infrastructure.query.CarStatusPeriodView
import pl.ambit.calculations.infrastructure.toUtcColumn

/** Wejście wyliczenia: tylko to, co zachodzi na miesiąc (jak warunki w hr.project_days). */
@ApplicationScoped
class JpaCarBonusInputs(private val em: EntityManager) : CarBonusInputs {

    override fun load(month: YearMonth, employeeId: Int?, workingDaysOnly: Boolean): CarBonusInput {
        val from = month.atDay(1)
        val to = month.atEndOfMonth()

        val calendar = em.createQuery(
            "select c from CalendarDayEntity c where c.dayDate between :from and :to order by c.dayDate",
            CalendarDayEntity::class.java,
        ).setParameter("from", from).setParameter("to", to).resultList
            .map { CalendarDay(it.dayDate, it.workingDay) }

        // przypisania, które zachodzą na miesiąc; osobne zapytanie zamiast ":id is null or ..." (jeden plan na przypadek)
        val overlap = "a.startDate <= :to and (a.endDate is null or a.endDate >= :from)"
        val assignmentQuery = if (employeeId == null) {
            em.createQuery("select a from AssignmentEntity a where $overlap", AssignmentEntity::class.java)
        } else {
            em.createQuery("select a from AssignmentEntity a where $overlap and a.employeeId = :employeeId", AssignmentEntity::class.java)
                .setParameter("employeeId", employeeId)
        }
        val assignments = assignmentQuery.setParameter("from", from).setParameter("to", to).resultList
            .map { Assignment(it.employeeId, it.projectCode, it.startDate, it.endDate) }

        val employeeIds = assignments.map { it.employeeId }.distinct()
        val periods = if (employeeIds.isEmpty()) {
            emptyList()
        } else {
            em.createQuery(
                """
                select p from CarStatusPeriodView p
                where p.employeeId in :ids and p.validFrom <= :to and (p.validTo is null or p.validTo >= :from)
                """.trimIndent(),
                CarStatusPeriodView::class.java,
            ).setParameter("ids", employeeIds).setParameter("from", from).setParameter("to", to).resultList
                .map { CarStatusPeriod(it.employeeId, it.carCode, it.plateNo, it.validFrom, it.validTo) }
        }

        val rates = em.createQuery(
            "select r from CarRateEntity r where r.validFrom <= :to and (r.validTo is null or r.validTo >= :from)",
            CarRateEntity::class.java,
        ).setParameter("from", from).setParameter("to", to).resultList
            .map { CarRate(it.rateCode, it.validFrom, it.validTo, it.amountEur) }

        return CarBonusInput(month, calendar, assignments, periods, rates, workingDaysOnly)
    }
}

/** PESSIMISTIC_WRITE na SQL Serverze = WITH (UPDLOCK, HOLDLOCK, ROWLOCK): blokada do końca transakcji. */
@ApplicationScoped
class JpaPayrollMonths(private val em: EntityManager) : PayrollMonths {

    override fun lock(month: YearMonth): PayrollMonth? =
        em.find(PayrollMonthEntity::class.java, month.atDay(1), LockModeType.PESSIMISTIC_WRITE)?.toDomain()

    override fun lockClosedFrom(from: YearMonth): List<YearMonth> =
        em.createQuery(
            "select p from PayrollMonthEntity p where p.monthStart >= :from and p.closedAt is not null order by p.monthStart",
            PayrollMonthEntity::class.java,
        ).setParameter("from", from.atDay(1)).setLockMode(LockModeType.PESSIMISTIC_WRITE).resultList
            .map { YearMonth.from(it.monthStart) }

    override fun create(month: YearMonth): PayrollMonth {
        em.persist(PayrollMonthEntity(month.atDay(1), closedAt = null, closedBy = null))
        em.flush() // wiersz powstaje od razu, w tej transakcji - pod blokadą
        return PayrollMonth.open(month)
    }

    override fun save(month: PayrollMonth) {
        val entity = checkNotNull(em.find(PayrollMonthEntity::class.java, month.month.atDay(1))) { "Payroll month ${month.month} not found" }
        entity.closedAt = month.closedAt?.toUtcColumn()
        entity.closedBy = month.closedBy
    }

    override fun log(month: YearMonth, action: PayrollMonthAction, by: String, at: Instant, detail: String?) {
        em.persist(PayrollMonthLogEntity(month.atDay(1), action.code, at.toUtcColumn(), by, detail))
    }

    private fun PayrollMonthEntity.toDomain() =
        PayrollMonth.reconstitute(YearMonth.from(monthStart), closedAt?.fromUtcColumn(), closedBy)
}

@ApplicationScoped
class JpaCarBonusResults(private val em: EntityManager) : CarBonusResults {

    override fun replace(result: CarBonusResult, employeeId: Int?, by: String, at: Instant) {
        val monthStart = result.month.atDay(1)
        // dni usuwa ON DELETE CASCADE w bazie
        if (employeeId == null) {
            em.createStatement("delete from CarBonusMonthEntity m where m.monthStart = :month")
                .setParameter("month", monthStart).execute()
        } else {
            em.createStatement("delete from CarBonusMonthEntity m where m.monthStart = :month and m.employeeId = :employeeId")
                .setParameter("month", monthStart).setParameter("employeeId", employeeId).execute()
        }

        val calculatedAt = at.toUtcColumn()
        // najpierw wszystkie sumy, potem wszystkie dni: klucz obcy dnia wymaga sumy, a INSERT-y idą paczkami
        result.employees.forEach {
            em.persist(
                CarBonusMonthEntity(
                    monthStart = monthStart,
                    employeeId = it.employeeId,
                    projectDays = it.projectDays,
                    ownCarDays = it.ownCarDays,
                    companyCarDays = it.companyCarDays,
                    noCarDays = it.noCarDays,
                    bonusEur = it.bonusEur,
                    deductionEur = it.deductionEur,
                    totalEur = it.totalEur,
                    calculatedAt = calculatedAt,
                    calculatedBy = by,
                ),
            )
        }
        em.flush()
        result.employees.forEach { employee ->
            employee.days.forEach { em.persist(CarBonusDayEntity(monthStart, employee.employeeId, it.date, it.carCode, it.amountEur)) }
        }
        em.flush() // widoki odczytu (inne encje) czytane zaraz po zapisie muszą widzieć wynik
    }

    override fun summary(month: YearMonth): MonthSummary {
        val row = em.createQuery(
            "select count(m), coalesce(sum(m.totalEur), 0) from CarBonusMonthEntity m where m.monthStart = :month",
            Array<Any>::class.java,
        ).setParameter("month", month.atDay(1)).singleResult
        val total = (row[1] as? BigDecimal ?: BigDecimal(row[1].toString())).setScale(2)
        return MonthSummary((row[0] as Number).toInt(), total)
    }
}

@ApplicationScoped
class JpaCarStatusChanges(private val em: EntityManager) : CarStatusChanges {

    override fun upsert(change: CarStatusChange, by: String, at: Instant): Boolean {
        val key = CarStatusChangeKey(change.employeeId, change.effectiveFrom)
        val existing = em.find(CarStatusChangeEntity::class.java, key, LockModeType.PESSIMISTIC_WRITE)
        if (existing != null) {
            existing.carCode = change.carCode
            existing.plateNo = change.plateNo
            existing.recordedAt = at.toUtcColumn()
            existing.recordedBy = by
            return false
        }
        em.persist(CarStatusChangeEntity(change.employeeId, change.effectiveFrom, change.carCode, change.plateNo, at.toUtcColumn(), by))
        return true
    }

    override fun delete(employeeId: Int, effectiveFrom: LocalDate): Boolean =
        em.createStatement("delete from CarStatusChangeEntity c where c.employeeId = :employeeId and c.effectiveFrom = :effectiveFrom")
            .setParameter("employeeId", employeeId)
            .setParameter("effectiveFrom", effectiveFrom)
            .execute() > 0
}

@ApplicationScoped
class JpaEmployees(private val em: EntityManager) : Employees {
    override fun exists(employeeId: Int): Boolean = em.find(EmployeeEntity::class.java, employeeId) != null

    override fun create(fullName: String): Int {
        val entity = EmployeeEntity(fullName)
        em.persist(entity)
        em.flush() // IDENTITY: id nadaje baza przy INSERT
        return checkNotNull(entity.id) { "IDENTITY did not assign an employee id" }
    }

    override fun rename(employeeId: Int, fullName: String): Boolean {
        val entity = em.find(EmployeeEntity::class.java, employeeId) ?: return false
        entity.fullName = fullName
        return true
    }

    override fun isUsed(employeeId: Int): Boolean =
        listOf(
            "select count(a) from AssignmentEntity a where a.employeeId = :id",
            "select count(c) from CarStatusChangeEntity c where c.employeeId = :id",
            "select count(m) from CarBonusMonthEntity m where m.employeeId = :id",
        ).any { em.createQuery(it, Long::class.javaObjectType).setParameter("id", employeeId).singleResult > 0 }

    override fun delete(employeeId: Int): Boolean =
        em.createStatement("delete from EmployeeEntity e where e.id = :id").setParameter("id", employeeId).execute() > 0
}

@ApplicationScoped
class JpaProjects(private val em: EntityManager) : Projects {
    override fun exists(code: String): Boolean = em.find(ProjectEntity::class.java, code) != null

    override fun create(project: Project, by: String, at: Instant) {
        em.persist(ProjectEntity(project.code, project.name, at.toUtcColumn(), by))
    }

    override fun rename(code: String, name: String): Boolean {
        val entity = em.find(ProjectEntity::class.java, code) ?: return false
        entity.name = name
        return true
    }

    override fun isUsed(code: String): Boolean =
        em.createQuery("select count(a) from AssignmentEntity a where a.projectCode = :code", Long::class.javaObjectType)
            .setParameter("code", code).singleResult > 0

    override fun delete(code: String): Boolean =
        em.createStatement("delete from ProjectEntity p where p.code = :code").setParameter("code", code).execute() > 0
}

@ApplicationScoped
class JpaAssignments(private val em: EntityManager) : Assignments {
    override fun lock(id: Int): StoredAssignment? =
        em.find(AssignmentEntity::class.java, id, LockModeType.PESSIMISTIC_WRITE)?.toStored()

    override fun of(employeeId: Int, projectCode: String): List<StoredAssignment> =
        em.createQuery(
            "select a from AssignmentEntity a where a.employeeId = :employeeId and a.projectCode = :code order by a.startDate",
            AssignmentEntity::class.java,
        ).setParameter("employeeId", employeeId).setParameter("code", projectCode).resultList.map { it.toStored() }

    override fun create(assignment: Assignment): Int {
        val entity = AssignmentEntity(assignment.employeeId, assignment.projectCode, assignment.startDate, assignment.endDate)
        em.persist(entity)
        em.flush() // IDENTITY: id nadaje baza przy INSERT
        return checkNotNull(entity.id) { "IDENTITY did not assign an assignment id" }
    }

    override fun update(id: Int, assignment: Assignment) {
        val entity = checkNotNull(em.find(AssignmentEntity::class.java, id)) { "Assignment $id not found" }
        entity.employeeId = assignment.employeeId
        entity.projectCode = assignment.projectCode
        entity.startDate = assignment.startDate
        entity.endDate = assignment.endDate
    }

    override fun delete(id: Int) {
        em.createStatement("delete from AssignmentEntity a where a.id = :id").setParameter("id", id).execute()
    }

    private fun AssignmentEntity.toStored() =
        StoredAssignment(checkNotNull(id) { "Stored assignment without id" }, Assignment(employeeId, projectCode, startDate, endDate))
}
