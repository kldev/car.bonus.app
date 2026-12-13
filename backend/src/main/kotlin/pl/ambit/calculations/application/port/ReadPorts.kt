package pl.ambit.calculations.application.port

import java.math.BigDecimal
import java.time.LocalDate
import java.time.LocalDateTime
import java.time.YearMonth
import pl.ambit.calculations.domain.carbonus.CarCode

/** Odczyt z widoków hr.*_list - modele odczytu dla API, nie typy domeny. */
interface CarBonusQueries {
    fun months(month: YearMonth, employeeId: Int?): List<CarBonusMonthItem>

    fun days(month: YearMonth, employeeId: Int): List<CarBonusDayItem>
}

interface PayrollMonthQueries {
    fun list(): List<PayrollMonthItem>

    fun log(month: YearMonth): List<PayrollMonthLogItem>
}

interface CarStatusQueries {
    fun periods(employeeId: Int): List<CarStatusPeriodItem>
}

interface EmployeeQueries {
    fun list(): List<EmployeeItem>

    fun find(employeeId: Int): EmployeeItem?
}

interface ProjectQueries {
    fun list(): List<ProjectItem>

    fun find(code: String): ProjectItem?
}

interface AssignmentQueries {
    /** Filtry opcjonalne; kolejność: pracownik, początek. */
    fun list(employeeId: Int?, projectCode: String?): List<AssignmentItem>

    fun find(id: Int): AssignmentItem?
}

data class EmployeeItem(val id: Int, val fullName: String, val assignmentCount: Int, val activeAssignmentCount: Int)

data class ProjectItem(
    val code: String,
    val name: String,
    val employeeCount: Int,
    val activeEmployeeCount: Int,
    val createdAt: LocalDateTime,
    val createdBy: String,
)

data class AssignmentItem(
    val id: Int,
    val employeeId: Int,
    val fullName: String,
    val projectCode: String,
    val projectName: String,
    val startDate: LocalDate,
    val endDate: LocalDate?,
)

data class CarBonusMonthItem(
    val month: YearMonth,
    val employeeId: Int,
    val fullName: String,
    val projectDays: Int,
    val ownCarDays: Int,
    val companyCarDays: Int,
    val noCarDays: Int,
    val bonusEur: BigDecimal,
    val deductionEur: BigDecimal,
    val totalEur: BigDecimal,
    val calculatedAt: LocalDateTime,
    val calculatedBy: String,
    val closed: Boolean,
)

data class CarBonusDayItem(
    val date: LocalDate,
    val workingDay: Boolean,
    val holidayName: String?,
    val carCode: CarCode,
    val amountEur: BigDecimal,
)

data class PayrollMonthItem(
    val month: YearMonth,
    val closed: Boolean,
    val closedAt: LocalDateTime?,
    val closedBy: String?,
    val employeeCount: Long,
    val totalEur: BigDecimal,
)

data class PayrollMonthLogItem(
    val id: Int,
    val month: YearMonth,
    val action: String,
    val actedAt: LocalDateTime,
    val actedBy: String,
    val detail: String?,
)

data class CarStatusPeriodItem(
    val carCode: CarCode,
    val plateNo: String?,
    val validFrom: LocalDate,
    val validTo: LocalDate?,
)
