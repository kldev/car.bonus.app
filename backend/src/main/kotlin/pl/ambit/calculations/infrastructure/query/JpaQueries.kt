package pl.ambit.calculations.infrastructure.query

import jakarta.enterprise.context.ApplicationScoped
import jakarta.persistence.EntityManager
import java.time.YearMonth
import pl.ambit.calculations.application.port.AssignmentItem
import pl.ambit.calculations.application.port.AssignmentQueries
import pl.ambit.calculations.application.port.CarBonusDayItem
import pl.ambit.calculations.application.port.CarBonusMonthItem
import pl.ambit.calculations.application.port.CarBonusQueries
import pl.ambit.calculations.application.port.CarStatusPeriodItem
import pl.ambit.calculations.application.port.CarStatusQueries
import pl.ambit.calculations.application.port.EmployeeItem
import pl.ambit.calculations.application.port.EmployeeQueries
import pl.ambit.calculations.application.port.PayrollMonthItem
import pl.ambit.calculations.application.port.PayrollMonthLogItem
import pl.ambit.calculations.application.port.PayrollMonthQueries
import pl.ambit.calculations.application.port.ProjectItem
import pl.ambit.calculations.application.port.ProjectQueries

@ApplicationScoped
class JpaCarBonusQueries(private val em: EntityManager) : CarBonusQueries {

    override fun months(month: YearMonth, employeeId: Int?): List<CarBonusMonthItem> {
        val query = if (employeeId == null) {
            em.createQuery("select v from CarBonusMonthListView v where v.monthStart = :month order by v.employeeId", CarBonusMonthListView::class.java)
        } else {
            em.createQuery(
                "select v from CarBonusMonthListView v where v.monthStart = :month and v.employeeId = :employeeId",
                CarBonusMonthListView::class.java,
            ).setParameter("employeeId", employeeId)
        }
        return query.setParameter("month", month.atDay(1)).resultList.map {
            CarBonusMonthItem(
                month = YearMonth.from(it.monthStart),
                employeeId = it.employeeId,
                fullName = it.fullName,
                projectDays = it.projectDays,
                ownCarDays = it.ownCarDays,
                companyCarDays = it.companyCarDays,
                noCarDays = it.noCarDays,
                bonusEur = it.bonusEur,
                deductionEur = it.deductionEur,
                totalEur = it.totalEur,
                calculatedAt = it.calculatedAt,
                calculatedBy = it.calculatedBy,
                closed = it.closed,
            )
        }
    }

    override fun days(month: YearMonth, employeeId: Int): List<CarBonusDayItem> =
        em.createQuery(
            "select v from CarBonusDayListView v where v.monthStart = :month and v.employeeId = :employeeId order by v.dayDate",
            CarBonusDayListView::class.java,
        ).setParameter("month", month.atDay(1)).setParameter("employeeId", employeeId).resultList
            .map { CarBonusDayItem(it.dayDate, it.workingDay, it.holidayName, it.carCode, it.amountEur) }
}

@ApplicationScoped
class JpaPayrollMonthQueries(private val em: EntityManager) : PayrollMonthQueries {

    override fun list(): List<PayrollMonthItem> =
        em.createQuery("select v from PayrollMonthListView v order by v.monthStart desc", PayrollMonthListView::class.java)
            .resultList
            .map { PayrollMonthItem(YearMonth.from(it.monthStart), it.closed, it.closedAt, it.closedBy, it.employeeCount, it.totalEur) }

    override fun log(month: YearMonth): List<PayrollMonthLogItem> =
        em.createQuery("select v from PayrollMonthLogListView v where v.monthStart = :month order by v.id", PayrollMonthLogListView::class.java)
            .setParameter("month", month.atDay(1))
            .resultList
            .map { PayrollMonthLogItem(it.id, YearMonth.from(it.monthStart), it.actionCode, it.actedAt, it.actedBy, it.detail) }
}

@ApplicationScoped
class JpaCarStatusQueries(private val em: EntityManager) : CarStatusQueries {
    override fun periods(employeeId: Int): List<CarStatusPeriodItem> =
        em.createQuery("select p from CarStatusPeriodView p where p.employeeId = :employeeId order by p.validFrom", CarStatusPeriodView::class.java)
            .setParameter("employeeId", employeeId)
            .resultList
            .map { CarStatusPeriodItem(it.carCode, it.plateNo, it.validFrom, it.validTo) }
}

@ApplicationScoped
class JpaEmployeeQueries(private val em: EntityManager) : EmployeeQueries {

    override fun list(): List<EmployeeItem> =
        em.createQuery("select e from EmployeeListView e order by e.fullName, e.id", EmployeeListView::class.java)
            .resultList.map { it.toItem() }

    override fun find(employeeId: Int): EmployeeItem? = em.find(EmployeeListView::class.java, employeeId)?.toItem()

    private fun EmployeeListView.toItem() = EmployeeItem(id, fullName, assignmentCount, activeAssignmentCount)
}

@ApplicationScoped
class JpaProjectQueries(private val em: EntityManager) : ProjectQueries {

    override fun list(): List<ProjectItem> =
        em.createQuery("select p from ProjectListView p order by p.code", ProjectListView::class.java)
            .resultList.map { it.toItem() }

    override fun find(code: String): ProjectItem? = em.find(ProjectListView::class.java, code)?.toItem()

    private fun ProjectListView.toItem() = ProjectItem(code, name, employeeCount, activeEmployeeCount, createdAt, createdBy)
}

@ApplicationScoped
class JpaAssignmentQueries(private val em: EntityManager) : AssignmentQueries {

    override fun list(employeeId: Int?, projectCode: String?): List<AssignmentItem> {
        val filters = listOfNotNull(
            employeeId?.let { "a.employeeId = :employeeId" },
            projectCode?.let { "a.projectCode = :projectCode" },
        )
        val where = if (filters.isEmpty()) "" else filters.joinToString(" and ", prefix = " where ")
        val query = em.createQuery(
            "select a from AssignmentListView a$where order by a.fullName, a.employeeId, a.startDate, a.id",
            AssignmentListView::class.java,
        )
        employeeId?.let { query.setParameter("employeeId", it) }
        projectCode?.let { query.setParameter("projectCode", it) }
        return query.resultList.map { it.toItem() }
    }

    override fun find(id: Int): AssignmentItem? = em.find(AssignmentListView::class.java, id)?.toItem()

    private fun AssignmentListView.toItem() = AssignmentItem(id, employeeId, fullName, projectCode, projectName, startDate, endDate)
}
