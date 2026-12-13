package pl.ambit.calculations.infrastructure.query

import jakarta.persistence.Column
import jakarta.persistence.Entity
import jakarta.persistence.EnumType
import jakarta.persistence.Enumerated
import jakarta.persistence.Id
import jakarta.persistence.IdClass
import jakarta.persistence.Table
import java.io.Serializable
import java.math.BigDecimal
import java.time.LocalDate
import java.time.LocalDateTime
import org.hibernate.annotations.Immutable
import org.hibernate.annotations.JdbcTypeCode
import org.hibernate.annotations.Nationalized
import org.hibernate.type.SqlTypes
import pl.ambit.calculations.domain.carbonus.CarCode
import pl.ambit.calculations.infrastructure.persistence.DayKey
import pl.ambit.calculations.infrastructure.persistence.MonthEmployeeKey

// Encje na WIDOKACH: @Immutable, więc Hibernate nigdy ich nie zapisze. Tylko do odczytu.
// Pola wypełnia Hibernate przez refleksję (konstruktor bezargumentowy z pluginu kotlin-jpa).

data class PeriodKey(var employeeId: Int? = null, var validFrom: LocalDate? = null) : Serializable

@Entity
@Immutable
@Table(schema = "hr", name = "car_status_periods")
@IdClass(PeriodKey::class)
class CarStatusPeriodView(
    @Id @Column(name = "employee_id") var employeeId: Int,
    @Id @Column(name = "valid_from") var validFrom: LocalDate,
    @Column(name = "valid_to") var validTo: LocalDate?,
    @Enumerated(EnumType.STRING) @Column(name = "car_code") var carCode: CarCode,
    @Column(name = "plate_no") var plateNo: String?,
)

@Entity
@Immutable
@Table(schema = "hr", name = "car_bonus_month_list")
@IdClass(MonthEmployeeKey::class)
class CarBonusMonthListView(
    @Id @Column(name = "month_start") var monthStart: LocalDate,
    @Id @Column(name = "employee_id") var employeeId: Int,
    @Nationalized @Column(name = "full_name") var fullName: String,
    @JdbcTypeCode(SqlTypes.SMALLINT) @Column(name = "project_days") var projectDays: Int,
    @JdbcTypeCode(SqlTypes.SMALLINT) @Column(name = "own_car_days") var ownCarDays: Int,
    @JdbcTypeCode(SqlTypes.SMALLINT) @Column(name = "company_car_days") var companyCarDays: Int,
    @JdbcTypeCode(SqlTypes.SMALLINT) @Column(name = "no_car_days") var noCarDays: Int,
    @Column(name = "bonus_eur") var bonusEur: BigDecimal,
    @Column(name = "deduction_eur") var deductionEur: BigDecimal,
    @Column(name = "total_eur") var totalEur: BigDecimal,
    @Column(name = "calculated_at") var calculatedAt: LocalDateTime,
    @Nationalized @Column(name = "calculated_by") var calculatedBy: String,
    @Column(name = "is_closed") var closed: Boolean,
)

@Entity
@Immutable
@Table(schema = "hr", name = "car_bonus_day_list")
@IdClass(DayKey::class)
class CarBonusDayListView(
    @Id @Column(name = "month_start") var monthStart: LocalDate,
    @Id @Column(name = "employee_id") var employeeId: Int,
    @Id @Column(name = "day_date") var dayDate: LocalDate,
    @Column(name = "is_working_day") var workingDay: Boolean,
    @Nationalized @Column(name = "holiday_name") var holidayName: String?,
    @Enumerated(EnumType.STRING) @Column(name = "car_code") var carCode: CarCode,
    @Column(name = "amount_eur") var amountEur: BigDecimal,
)

@Entity
@Immutable
@Table(schema = "hr", name = "payroll_month_list")
class PayrollMonthListView(
    @Id @Column(name = "month_start") var monthStart: LocalDate,
    @Column(name = "closed_at") var closedAt: LocalDateTime?,
    @Nationalized @Column(name = "closed_by") var closedBy: String?,
    @Column(name = "is_closed") var closed: Boolean,
    @Column(name = "employee_count") var employeeCount: Long,
    @Column(name = "total_eur") var totalEur: BigDecimal,
)

@Entity
@Immutable
@Table(schema = "hr", name = "payroll_month_log_list")
class PayrollMonthLogListView(
    @Id @Column(name = "id") var id: Int,
    @Column(name = "month_start") var monthStart: LocalDate,
    @Column(name = "action_code") var actionCode: String,
    @Column(name = "acted_at") var actedAt: LocalDateTime,
    @Nationalized @Column(name = "acted_by") var actedBy: String,
    @Nationalized @Column(name = "detail") var detail: String?,
)

@Entity
@Immutable
@Table(schema = "hr", name = "employees_list")
class EmployeeListView(
    @Id @Column(name = "id") var id: Int,
    @Nationalized @Column(name = "full_name") var fullName: String,
    @Column(name = "assignment_count") var assignmentCount: Int,
    @Column(name = "active_assignment_count") var activeAssignmentCount: Int,
)

@Entity
@Immutable
@Table(schema = "hr", name = "projects_list")
class ProjectListView(
    @Id @Column(name = "code") var code: String,
    @Nationalized @Column(name = "name") var name: String,
    @Column(name = "created_at") var createdAt: LocalDateTime,
    @Nationalized @Column(name = "created_by") var createdBy: String,
    @Column(name = "employee_count") var employeeCount: Int,
    @Column(name = "active_employee_count") var activeEmployeeCount: Int,
)

@Entity
@Immutable
@Table(schema = "hr", name = "assignments_list")
class AssignmentListView(
    @Id @Column(name = "id") var id: Int,
    @Column(name = "employee_id") var employeeId: Int,
    @Nationalized @Column(name = "full_name") var fullName: String,
    @Column(name = "project_code") var projectCode: String,
    @Nationalized @Column(name = "project_name") var projectName: String,
    @Column(name = "start_date") var startDate: LocalDate,
    @Column(name = "end_date") var endDate: LocalDate?,
)
