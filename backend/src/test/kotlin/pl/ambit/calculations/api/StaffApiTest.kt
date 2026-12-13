package pl.ambit.calculations.api

import io.quarkus.test.junit.QuarkusTest
import io.restassured.RestAssured.given
import io.restassured.http.ContentType
import io.restassured.response.Response
import org.hamcrest.Matchers.contains
import org.hamcrest.Matchers.endsWith
import org.hamcrest.Matchers.equalTo
import org.hamcrest.Matchers.everyItem
import org.hamcrest.Matchers.hasItems
import org.hamcrest.Matchers.hasSize
import org.hamcrest.Matchers.nullValue
import org.junit.jupiter.api.MethodOrderer
import org.junit.jupiter.api.Order
import org.junit.jupiter.api.Test
import org.junit.jupiter.api.TestMethodOrder

/**
 * Pracownicy, projekty i przypisania przez REST na SQL Serverze (Dev Services).
 * Dane testu w 2027 roku i na własnym pracowniku - nie ruszają scenariusza z artykułu (CarBonusApiTest),
 * bo baza jest wspólna dla klas testów.
 */
@QuarkusTest
@TestMethodOrder(MethodOrderer.OrderAnnotation::class)
class StaffApiTest {

    companion object {
        private var employeeId = 0
        private var assignmentId = 0
    }

    private fun json(body: String) = given().contentType(ContentType.JSON).body(body)

    private fun problem(response: Response, status: Int, vararg codes: String) {
        response.then().statusCode(status)
            .contentType("application/problem+json")
            .body("problems.code", contains(*codes))
    }

    @Test
    @Order(1)
    fun `projekty z demo i nowy projekt`() {
        given().get("/api/projects").then().statusCode(200)
            .body("code", hasItems("PRJ-A", "PRJ-B", "PRJ-C"))
            .body("find { it.code == 'PRJ-B' }.name", equalTo("Migracja danych"))
            .body("find { it.code == 'PRJ-B' }.employeeCount", equalTo(2))

        json("""{"code":" prj-x ","name":"Projekt testowy"}""").post("/api/projects")
            .then().statusCode(201)
            .header("Location", endsWith("/api/projects/PRJ-X"))
            .body("code", equalTo("PRJ-X"))
            .body("employeeCount", equalTo(0))
            .body("createdBy", equalTo("app"))

        problem(json("""{"code":"PRJ-X","name":"Drugi"}""").post("/api/projects"), 409, "project.exists")
        problem(json("""{"code":"P_1","name":" "}""").post("/api/projects"), 400, "project.code_invalid", "project.name_required")

        json("""{"name":"Projekt X"}""").put("/api/projects/prj-x").then().statusCode(200).body("name", equalTo("Projekt X"))
        problem(json("""{"name":"Nic"}""").put("/api/projects/NIE-MA"), 404, "project.not_found")
    }

    @Test
    @Order(2)
    fun `nowy pracownik`() {
        employeeId = json("""{"fullName":"  Ewa Test "}""").post("/api/employees")
            .then().statusCode(201)
            .body("fullName", equalTo("Ewa Test"))
            .body("assignmentCount", equalTo(0))
            .extract().path("id")

        problem(json("{}").post("/api/employees"), 400, "employee.name_required")

        json("""{"fullName":"Ewa Testowa"}""").put("/api/employees/$employeeId").then().statusCode(200).body("fullName", equalTo("Ewa Testowa"))
        problem(json("""{"fullName":"X"}""").put("/api/employees/999"), 404, "employee.not_found")
        given().get("/api/employees").then().body("fullName", hasItems("Anna", "Ewa Testowa"))
    }

    @Test
    @Order(3)
    fun `przypisanie do projektu i odmowy`() {
        assignmentId = json("""{"employeeId":$employeeId,"projectCode":"prj-x","startDate":"2027-02-01","endDate":"2027-03-31"}""")
            .post("/api/assignments")
            .then().statusCode(201)
            .body("fullName", equalTo("Ewa Testowa"))
            .body("projectCode", equalTo("PRJ-X"))
            .body("projectName", equalTo("Projekt X"))
            .extract().path("id")

        problem(
            json("""{"employeeId":$employeeId,"projectCode":"PRJ-X","startDate":"2027-03-15"}""").post("/api/assignments"),
            409,
            "assignment.overlap",
        )
        problem(
            json("""{"employeeId":$employeeId,"projectCode":"PRJ-X","startDate":"2027-05-10","endDate":"2027-05-01"}""").post("/api/assignments"),
            400,
            "assignment.end_before_start",
        )
        problem(json("""{"employeeId":$employeeId,"projectCode":"NIE-MA","startDate":"2027-05-01"}""").post("/api/assignments"), 404, "project.not_found")
        problem(json("""{"employeeId":999,"projectCode":"PRJ-X","startDate":"2027-05-01"}""").post("/api/assignments"), 404, "employee.not_found")
        problem(json("""{"employeeId":$employeeId,"projectCode":"PRJ-X","startDate":"1.05.2027"}""").post("/api/assignments"), 400, "date.invalid")
        problem(json("{}").post("/api/assignments"), 400, "assignment.employee_required", "assignment.project_required", "assignment.start_required")

        given().get("/api/assignments?employeeId=$employeeId").then().statusCode(200)
            .body("$", hasSize<Any>(1))
            .body("[0].endDate", equalTo("2027-03-31"))
        given().get("/api/assignments?projectCode=prj-b").then().body("employeeId", contains(2, 3)).body("projectCode", everyItem(equalTo("PRJ-B")))
        given().get("/api/projects/PRJ-X").then().body("employeeCount", equalTo(1)).body("activeEmployeeCount", equalTo(1))
    }

    @Test
    @Order(4)
    fun `projektu i pracownika z przypisaniami nie da sie usunac`() {
        problem(given().delete("/api/projects/PRJ-X"), 409, "project.in_use")
        problem(given().delete("/api/employees/$employeeId"), 409, "employee.in_use")
        problem(given().delete("/api/employees/1"), 409, "employee.in_use")
    }

    @Test
    @Order(5)
    fun `zamkniety miesiac blokuje zmiany przypisan, ktore go dotykaja`() {
        given().post("/api/car-bonus/2027-02/calculate?employeeId=$employeeId").then().statusCode(200)
            .body("[0].projectDays", equalTo(20))
        given().post("/api/payroll-months/2027-02/close").then().statusCode(204)

        // skrócenie do marca zabrałoby dni z zamkniętego lutego
        problem(
            json("""{"employeeId":$employeeId,"projectCode":"PRJ-X","startDate":"2027-03-01","endDate":"2027-03-31"}""").put("/api/assignments/$assignmentId"),
            409,
            "assignment.closed_month",
        )
        problem(given().delete("/api/assignments/$assignmentId"), 409, "assignment.closed_month")
        problem(
            json("""{"employeeId":$employeeId,"projectCode":"PRJ-A","startDate":"2027-01-15"}""").post("/api/assignments"),
            409,
            "assignment.closed_month",
        )

        // marzec jest otwarty: przedłużenie bez końca i nowe przypisanie od marca przechodzą
        json("""{"employeeId":$employeeId,"projectCode":"PRJ-X","startDate":"2027-02-01"}""").put("/api/assignments/$assignmentId")
            .then().statusCode(200).body("endDate", nullValue())
        val marchId: Int = json("""{"employeeId":$employeeId,"projectCode":"PRJ-A","startDate":"2027-03-01","endDate":"2027-03-31"}""")
            .post("/api/assignments").then().statusCode(201).extract().path("id")
        given().delete("/api/assignments/$marchId").then().statusCode(204)
        problem(given().delete("/api/assignments/$marchId"), 404, "assignment.not_found")
    }

    @Test
    @Order(6)
    fun `pracownik i projekt bez historii sa usuwane`() {
        val id: Int = json("""{"fullName":"Do usunięcia"}""").post("/api/employees").then().statusCode(201).extract().path("id")
        given().delete("/api/employees/$id").then().statusCode(204)
        problem(given().get("/api/employees/$id"), 404, "employee.not_found")

        json("""{"code":"PRJ-DEL","name":"Do usunięcia"}""").post("/api/projects").then().statusCode(201)
        given().delete("/api/projects/prj-del").then().statusCode(204)
        problem(given().delete("/api/projects/PRJ-DEL"), 404, "project.not_found")
    }
}
