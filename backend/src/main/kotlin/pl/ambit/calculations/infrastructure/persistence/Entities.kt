package pl.ambit.calculations.infrastructure.persistence

import jakarta.persistence.Column
import jakarta.persistence.Entity
import jakarta.persistence.EnumType
import jakarta.persistence.Enumerated
import jakarta.persistence.GeneratedValue
import jakarta.persistence.GenerationType
import jakarta.persistence.Id
import jakarta.persistence.IdClass
import jakarta.persistence.Table
import java.io.Serializable
import java.math.BigDecimal
import java.time.LocalDate
import java.time.LocalDateTime
import org.hibernate.annotations.JdbcTypeCode
import org.hibernate.annotations.Nationalized
import org.hibernate.type.SqlTypes
import pl.ambit.calculations.domain.carbonus.CarCode

// Encje na TABELACH schematu hr (i dbo.calendar). Domena ich nie zna - mapowanie w repozytoriach.
// Kolumny nvarchar oznaczone @Nationalized (połączenie wysyła String jako varchar).

data class MonthEmployeeKey(var monthStart: LocalDate? = null, var employeeId: Int? = null) : Serializable

data class DayKey(var monthStart: LocalDate? = null, var employeeId: Int? = null, var dayDate: LocalDate? = null) : Serializable

data class CarStatusChangeKey(var employeeId: Int? = null, var effectiveFrom: LocalDate? = null) : Serializable

data class CarRateKey(var rateCode: CarCode? = null, var validFrom: LocalDate? = null) : Serializable

@Entity
@Table(schema = "dbo", name = "calendar")
class CalendarDayEntity(
    @Id @Column(name = "day_date") var dayDate: LocalDate,
    @Column(name = "is_working_day", nullable = false) var workingDay: Boolean,
    @Nationalized @Column(name = "holiday_name") var holidayName: String?,
)

@Entity
@Table(schema = "hr", name = "employees")
class EmployeeEntity(
    @Nationalized @Column(name = "full_name", nullable = false) var fullName: String,
) {
    @Id
    @GeneratedValue(strategy = GenerationType.IDENTITY)
    @Column(name = "id")
    var id: Int? = null
}

@Entity
@Table(schema = "hr", name = "projects")
class ProjectEntity(
    @Id @Column(name = "code") var code: String,
    @Nationalized @Column(name = "name", nullable = false) var name: String,
    @Column(name = "created_at", nullable = false) var createdAt: LocalDateTime,
    @Nationalized @Column(name = "created_by", nullable = false) var createdBy: String,
)

@Entity
@Table(schema = "hr", name = "assignments")
class AssignmentEntity(
    @Column(name = "employee_id", nullable = false) var employeeId: Int,
    @Column(name = "project_code", nullable = false) var projectCode: String,
    @Column(name = "start_date", nullable = false) var startDate: LocalDate,
    @Column(name = "end_date") var endDate: LocalDate?,
) {
    @Id
    @GeneratedValue(strategy = GenerationType.IDENTITY)
    @Column(name = "id")
    var id: Int? = null
}

@Entity
@Table(schema = "hr", name = "car_rates")
@IdClass(CarRateKey::class)
class CarRateEntity(
    @Id @Enumerated(EnumType.STRING) @Column(name = "rate_code") var rateCode: CarCode,
    @Id @Column(name = "valid_from") var validFrom: LocalDate,
    @Column(name = "valid_to") var validTo: LocalDate?,
    @Column(name = "amount_eur", nullable = false, precision = 9, scale = 2) var amountEur: BigDecimal,
)

@Entity
@Table(schema = "hr", name = "car_status_changes")
@IdClass(CarStatusChangeKey::class)
class CarStatusChangeEntity(
    @Id @Column(name = "employee_id") var employeeId: Int,
    @Id @Column(name = "effective_from") var effectiveFrom: LocalDate,
    @Enumerated(EnumType.STRING) @Column(name = "car_code", nullable = false) var carCode: CarCode,
    @Column(name = "plate_no") var plateNo: String?,
    @Column(name = "recorded_at", nullable = false) var recordedAt: LocalDateTime,
    @Nationalized @Column(name = "recorded_by", nullable = false) var recordedBy: String,
)

@Entity
@Table(schema = "hr", name = "payroll_month")
class PayrollMonthEntity(
    @Id @Column(name = "month_start") var monthStart: LocalDate,
    @Column(name = "closed_at") var closedAt: LocalDateTime?,
    @Nationalized @Column(name = "closed_by") var closedBy: String?,
)

@Entity
@Table(schema = "hr", name = "payroll_month_log")
class PayrollMonthLogEntity(
    @Column(name = "month_start", nullable = false) var monthStart: LocalDate,
    @Column(name = "action_code", nullable = false) var actionCode: String,
    @Column(name = "acted_at", nullable = false) var actedAt: LocalDateTime,
    @Nationalized @Column(name = "acted_by", nullable = false) var actedBy: String,
    @Nationalized @Column(name = "detail") var detail: String?,
) {
    @Id
    @GeneratedValue(strategy = GenerationType.IDENTITY)
    @Column(name = "id")
    var id: Int? = null
}

@Entity
@Table(schema = "hr", name = "car_bonus_month")
@IdClass(MonthEmployeeKey::class)
class CarBonusMonthEntity(
    @Id @Column(name = "month_start") var monthStart: LocalDate,
    @Id @Column(name = "employee_id") var employeeId: Int,
    @JdbcTypeCode(SqlTypes.SMALLINT) @Column(name = "project_days", nullable = false) var projectDays: Int,
    @JdbcTypeCode(SqlTypes.SMALLINT) @Column(name = "own_car_days", nullable = false) var ownCarDays: Int,
    @JdbcTypeCode(SqlTypes.SMALLINT) @Column(name = "company_car_days", nullable = false) var companyCarDays: Int,
    @JdbcTypeCode(SqlTypes.SMALLINT) @Column(name = "no_car_days", nullable = false) var noCarDays: Int,
    @Column(name = "bonus_eur", nullable = false, precision = 9, scale = 2) var bonusEur: BigDecimal,
    @Column(name = "deduction_eur", nullable = false, precision = 9, scale = 2) var deductionEur: BigDecimal,
    @Column(name = "total_eur", nullable = false, precision = 9, scale = 2) var totalEur: BigDecimal,
    @Column(name = "calculated_at", nullable = false) var calculatedAt: LocalDateTime,
    @Nationalized @Column(name = "calculated_by", nullable = false) var calculatedBy: String,
)

@Entity
@Table(schema = "hr", name = "car_bonus_day")
@IdClass(DayKey::class)
class CarBonusDayEntity(
    @Id @Column(name = "month_start") var monthStart: LocalDate,
    @Id @Column(name = "employee_id") var employeeId: Int,
    @Id @Column(name = "day_date") var dayDate: LocalDate,
    @Enumerated(EnumType.STRING) @Column(name = "car_code", nullable = false) var carCode: CarCode,
    @Column(name = "amount_eur", nullable = false, precision = 9, scale = 2) var amountEur: BigDecimal,
)
