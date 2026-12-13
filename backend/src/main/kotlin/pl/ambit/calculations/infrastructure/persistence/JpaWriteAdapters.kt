package pl.ambit.calculations.infrastructure.persistence

import jakarta.enterprise.context.ApplicationScoped
import jakarta.persistence.EntityManager
import jakarta.persistence.LockModeType
import java.math.BigDecimal
import java.time.Instant
import java.time.LocalDate
import java.time.YearMonth
import pl.ambit.calculations.application.port.CarBonusInputs
import pl.ambit.calculations.application.port.CarBonusResults
import pl.ambit.calculations.application.port.CarStatusChanges
import pl.ambit.calculations.application.port.Employees
import pl.ambit.calculations.application.port.MonthSummary
import pl.ambit.calculations.application.port.PayrollMonthAction
import pl.ambit.calculations.application.port.PayrollMonths
import pl.ambit.calculations.domain.carbonus.Assignment
import pl.ambit.calculations.domain.carbonus.CalendarDay
import pl.ambit.calculations.domain.carbonus.CarBonusInput
import pl.ambit.calculations.domain.carbonus.CarBonusResult
import pl.ambit.calculations.domain.carbonus.CarRate
import pl.ambit.calculations.domain.carbonus.CarStatusChange
import pl.ambit.calculations.domain.carbonus.CarStatusPeriod
import pl.ambit.calculations.domain.payroll.PayrollMonth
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
            em.createQuery("delete from CarBonusMonthEntity m where m.monthStart = :month")
                .setParameter("month", monthStart).executeUpdate()
        } else {
            em.createQuery("delete from CarBonusMonthEntity m where m.monthStart = :month and m.employeeId = :employeeId")
                .setParameter("month", monthStart).setParameter("employeeId", employeeId).executeUpdate()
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
        em.createQuery("delete from CarStatusChangeEntity c where c.employeeId = :employeeId and c.effectiveFrom = :effectiveFrom")
            .setParameter("employeeId", employeeId)
            .setParameter("effectiveFrom", effectiveFrom)
            .executeUpdate() > 0
}

@ApplicationScoped
class JpaEmployees(private val em: EntityManager) : Employees {
    override fun exists(employeeId: Int): Boolean = em.find(EmployeeEntity::class.java, employeeId) != null
}
