package pl.ambit.calculations.api

import jakarta.ws.rs.DELETE
import jakarta.ws.rs.GET
import jakarta.ws.rs.POST
import jakarta.ws.rs.PUT
import jakarta.ws.rs.Path
import jakarta.ws.rs.PathParam
import jakarta.ws.rs.core.Response
import java.net.URI
import pl.ambit.calculations.application.port.EmployeeItem
import pl.ambit.calculations.application.port.EmployeeQueries
import pl.ambit.calculations.application.staff.EmployeeHandlers
import pl.ambit.calculations.domain.NotFoundException
import pl.ambit.calculations.domain.Problem

/** Pole nullable: brak w JSON-ie to błąd walidacji domeny (400 z kodem), nie błąd deserializacji. */
data class EmployeeRequest(val fullName: String? = null)

/** Pracownicy: lista z liczbą przypisań, dodanie, zmiana imienia i nazwiska, usunięcie (tylko bez historii). */
@Path("/api/employees")
class EmployeeResource(
    private val handlers: EmployeeHandlers,
    private val queries: EmployeeQueries,
) {
    @GET
    fun list(): List<EmployeeItem> = queries.list()

    @GET
    @Path("/{id}")
    fun get(@PathParam("id") id: Int): EmployeeItem = find(id)

    /** 201 z nowym pracownikiem i nagłówkiem Location. */
    @POST
    fun create(request: EmployeeRequest?): Response {
        val id = handlers.create(request?.fullName)
        return Response.created(URI.create("/api/employees/$id")).entity(find(id)).build()
    }

    @PUT
    @Path("/{id}")
    fun rename(@PathParam("id") id: Int, request: EmployeeRequest?): EmployeeItem {
        handlers.rename(id, request?.fullName)
        return find(id)
    }

    /** 204; 409 employee.in_use, gdy pracownik ma przypisania, stany auta albo wyniki. */
    @DELETE
    @Path("/{id}")
    fun delete(@PathParam("id") id: Int) = handlers.delete(id)

    private fun find(id: Int) =
        queries.find(id) ?: throw NotFoundException(Problem("employee.not_found", "#/employeeId", "Brak pracownika $id."))
}
