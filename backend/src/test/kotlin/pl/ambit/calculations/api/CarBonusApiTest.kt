package pl.ambit.calculations.api

import io.quarkus.test.junit.QuarkusTest
import io.restassured.RestAssured
import io.restassured.RestAssured.given
import io.restassured.config.JsonConfig
import io.restassured.http.ContentType
import io.restassured.common.config.NumberReturnType
import java.math.BigDecimal
import org.hamcrest.Matchers.comparesEqualTo
import org.hamcrest.Matchers.contains
import org.hamcrest.Matchers.equalTo
import org.hamcrest.Matchers.hasItems
import org.hamcrest.Matchers.hasSize
import org.junit.jupiter.api.BeforeAll
import org.junit.jupiter.api.MethodOrderer
import org.junit.jupiter.api.Order
import org.junit.jupiter.api.Test
import org.junit.jupiter.api.TestMethodOrder

/**
 * Scenariusz z artykułu przez REST, na prawdziwym SQL Serverze (Dev Services) z migracjami i danymi db/demo:
 * liczenie listopada, zamknięcie, odmowy, korekta po ponownym otwarciu, historia.
 * Kroki zależą od siebie (stan bazy), stąd kolejność.
 */
@QuarkusTest
@TestMethodOrder(MethodOrderer.OrderAnnotation::class)
class CarBonusApiTest {

    companion object {
        @JvmStatic
        @BeforeAll
        fun bigDecimals() {
            RestAssured.config = RestAssured.config()
                .jsonConfig(JsonConfig.jsonConfig().numberReturnType(NumberReturnType.BIG_DECIMAL))
        }

        private fun eur(text: String) = comparesEqualTo(BigDecimal(text))
    }

    @Test
    @Order(1)
    fun `podglad grudnia Anny - 21 dni po 6 EUR, bez zapisu`() {
        given().get("/api/car-bonus/2026-12/preview?employeeId=1")
            .then().statusCode(200)
            .body("$", hasSize<Any>(21))
            .body("[0].date", equalTo("2026-12-01"))
            .body("[0].carCode", equalTo("OWN_CAR"))
            .body("[0].amountEur", eur("6.00"))

        given().get("/api/car-bonus/2026-12").then().statusCode(200).body("$", hasSize<Any>(0))
    }

    @Test
    @Order(2)
    fun `liczenie listopada - Anna 100, Bartek 12, Celina 0, Darka nie ma`() {
        given().post("/api/car-bonus/2026-11-15/calculate")
            .then().statusCode(200)
            .body("employeeId", contains(1, 2, 3))
            .body("fullName", contains("Anna", "Bartek", "Celina"))
            .body("projectDays", contains(20, 20, 4))
            .body("[1].ownCarDays", equalTo(9))
            .body("[1].companyCarDays", equalTo(11))
            .body("[0].totalEur", eur("100.00"))
            .body("[1].totalEur", eur("12.00"))
            .body("[2].totalEur", eur("0.00"))
            .body("[0].calculatedBy", equalTo("app"))
            .body("[0].closed", equalTo(false))
    }

    @Test
    @Order(3)
    fun `zapisane dni Bartka - 20 dni zgodnych z suma`() {
        given().get("/api/car-bonus/2026-11/employees/2/days")
            .then().statusCode(200)
            .body("$", hasSize<Any>(20))
            .body("[0].date", equalTo("2026-11-02"))
            .body("[0].amountEur", eur("5.00"))
            .body("[19].carCode", equalTo("COMPANY_CAR"))
            .body("[19].amountEur", eur("-3.00"))
    }

    @Test
    @Order(4)
    fun `ponowne liczenie daje ten sam wynik, bez duplikatow`() {
        given().post("/api/car-bonus/2026-11/calculate").then().statusCode(200).body("$", hasSize<Any>(3))
        given().get("/api/car-bonus/2026-11/employees/2/days").then().body("$", hasSize<Any>(20))
    }

    @Test
    @Order(5)
    fun `zamkniecie i odmowy na zamknietym miesiacu`() {
        given().post("/api/payroll-months/2026-11/close").then().statusCode(204)

        problem(given().post("/api/car-bonus/2026-11/calculate"), 409, "payroll_month.closed")
        problem(given().post("/api/payroll-months/2026-11/close"), 409, "payroll_month.already_closed")
        problem(given().post("/api/payroll-months/2027-01/close"), 409, "payroll_month.not_calculated")
        problem(
            given().contentType(ContentType.JSON).body("""{"reason":"bo tak"}""").post("/api/payroll-months/2026-11/reopen"),
            400,
            "payroll_month.reopen_reason_required",
        )
        problem(
            given().contentType(ContentType.JSON).body("""{"carCode":"COMPANY_CAR","plateNo":"WE 900AA"}""")
                .put("/api/employees/2/car-status/2026-11-23"),
            409,
            "car_status.closed_month",
        )
        given().get("/api/car-bonus/2026-11").then().body("[0].closed", equalTo(true))
    }

    @Test
    @Order(6)
    fun `korekta - otwarcie z powodem, auto firmowe Bartka od 23 listopada, przeliczenie i zamkniecie`() {
        given().contentType(ContentType.JSON)
            .body("""{"reason":"Korekta: auto firmowe Bartka wydane 23.11, nie 16.11"}""")
            .post("/api/payroll-months/2026-11/reopen")
            .then().statusCode(204)
        given().delete("/api/employees/2/car-status/2026-11-16").then().statusCode(204)
        given().contentType(ContentType.JSON).body("""{"carCode":"COMPANY_CAR","plateNo":"WE 900AA"}""")
            .put("/api/employees/2/car-status/2026-11-23")
            .then().statusCode(201)

        given().post("/api/car-bonus/2026-11/calculate?employeeId=2")
            .then().statusCode(200)
            .body("$", hasSize<Any>(1))
            .body("[0].ownCarDays", equalTo(14))
            .body("[0].companyCarDays", equalTo(6))
            .body("[0].totalEur", eur("52.00"))

        given().post("/api/payroll-months/2026-11/close").then().statusCode(204)
    }

    @Test
    @Order(7)
    fun `historia miesiaca i lista miesiecy`() {
        given().get("/api/payroll-months/2026-11/log")
            .then().statusCode(200)
            .body("action", contains("calculated", "calculated", "closed", "reopened", "calculated", "closed"))
            .body("[2].detail", equalTo("pracowników: 3, suma EUR: 112.00"))
            .body("[3].detail", equalTo("Korekta: auto firmowe Bartka wydane 23.11, nie 16.11"))
            .body("[4].detail", equalTo("pracowników: 1, tylko employee_id = 2"))
            .body("[5].detail", equalTo("pracowników: 3, suma EUR: 152.00"))

        given().get("/api/payroll-months")
            .then().statusCode(200)
            .body("find { it.month == '2026-11' }.closed", equalTo(true))
            .body("find { it.month == '2026-11' }.totalEur", eur("152.00"))
    }

    @Test
    @Order(8)
    fun `zmiana od grudnia przy zamknietym listopadzie przechodzi, okresy z widoku`() {
        given().contentType(ContentType.JSON).body("""{"carCode":"NONE"}""")
            .put("/api/employees/1/car-status/2026-12-07").then().statusCode(201)
        given().contentType(ContentType.JSON).body("""{"carCode":"OWN_CAR","plateNo":"WX 11111"}""")
            .put("/api/employees/1/car-status/2026-12-14").then().statusCode(201)

        given().get("/api/employees/1/car-status")
            .then().statusCode(200)
            .body("validFrom", contains("2026-01-01", "2026-12-07", "2026-12-14"))
            .body("validTo", contains("2026-12-06", "2026-12-13", null))

        given().post("/api/car-bonus/2026-12/calculate?employeeId=1")
            .then().statusCode(200)
            .body("[0].ownCarDays", equalTo(16))
            .body("[0].noCarDays", equalTo(5))
            .body("[0].totalEur", eur("96.00"))
    }

    @Test
    @Order(9)
    fun `zle dane i brak obiektow`() {
        problem(
            given().contentType(ContentType.JSON).body("""{"carCode":"OWN_CAR"}""").put("/api/employees/1/car-status/2026-12-20"),
            400,
            "car_status.plate_required",
        )
        problem(
            given().contentType(ContentType.JSON).body("""{"carCode":"NONE"}""").put("/api/employees/999/car-status/2026-12-20"),
            404,
            "employee.not_found",
        )
        problem(given().delete("/api/employees/1/car-status/2026-12-20"), 404, "car_status.not_found")
        problem(given().get("/api/car-bonus/listopad"), 400, "month.invalid")
    }

    @Test
    @Order(10)
    fun `lista pracownikow do wyboru we froncie`() {
        given().get("/api/employees")
            .then().statusCode(200)
            // hasItems: StaffApiTest dodaje pracowników do tej samej bazy
            .body("fullName", hasItems("Anna", "Bartek", "Celina", "Darek"))
            .body("find { it.fullName == 'Anna' }.id", equalTo(1))
    }

    private fun problem(response: io.restassured.response.Response, status: Int, code: String) {
        response.then().statusCode(status)
            .contentType("application/problem+json")
            .body("problems[0].code", equalTo(code))
    }
}
