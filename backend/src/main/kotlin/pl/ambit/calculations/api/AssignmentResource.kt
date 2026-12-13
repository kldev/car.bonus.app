package pl.ambit.calculations.api

import jakarta.ws.rs.DELETE
import jakarta.ws.rs.GET
import jakarta.ws.rs.POST
import jakarta.ws.rs.PUT
import jakarta.ws.rs.Path
import jakarta.ws.rs.PathParam
import jakarta.ws.rs.QueryParam
import jakarta.ws.rs.core.Response
import java.net.URI
import pl.ambit.calculations.application.port.AssignmentItem
import pl.ambit.calculations.application.port.AssignmentQueries
import pl.ambit.calculations.application.staff.AssignmentCommand
import pl.ambit.calculations.application.staff.AssignmentHandlers
import pl.ambit.calculations.domain.NotFoundException
import pl.ambit.calculations.domain.Problem
import pl.ambit.calculations.domain.staff.ProjectPolicy

/** Daty jako tekst RRRR-MM-DD: zły format daje 400 z kodem date.invalid i wskaźnikiem pola, nie błąd Jacksona. */
data class AssignmentRequest(
    val employeeId: Int? = null,
    val projectCode: String? = null,
    val startDate: String? = null,
    val endDate: String? = null,
) {
    fun toCommand() = AssignmentCommand(
        employeeId = employeeId,
        projectCode = projectCode,
        startDate = startDate?.takeIf { it.isNotBlank() }?.let { parseDate(it, "#/startDate") },
        endDate = endDate?.takeIf { it.isNotBlank() }?.let { parseDate(it, "#/endDate") },
    )
}

/**
 * Przypisania pracowników do projektów (daty włącznie, endDate null = bez końca).
 * Zmiana dotykająca zamkniętego miesiąca = 409 assignment.closed_month; nakładające się okresy
 * tego samego pracownika na tym samym projekcie = 409 assignment.overlap.
 */
@Path("/api/assignments")
class AssignmentResource(
    private val handlers: AssignmentHandlers,
    private val queries: AssignmentQueries,
) {
    /** Filtry opcjonalne: ?employeeId=2, ?projectCode=PRJ-B. */
    @GET
    fun list(@QueryParam("employeeId") employeeId: Int?, @QueryParam("projectCode") projectCode: String?): List<AssignmentItem> =
        queries.list(employeeId, projectCode?.let(ProjectPolicy::normalizeCode)?.takeIf { it.isNotEmpty() })

    @GET
    @Path("/{id}")
    fun get(@PathParam("id") id: Int): AssignmentItem = find(id)

    @POST
    fun create(request: AssignmentRequest?): Response {
        val id = handlers.create((request ?: AssignmentRequest()).toCommand())
        return Response.created(URI.create("/api/assignments/$id")).entity(find(id)).build()
    }

    @PUT
    @Path("/{id}")
    fun update(@PathParam("id") id: Int, request: AssignmentRequest?): AssignmentItem {
        handlers.update(id, (request ?: AssignmentRequest()).toCommand())
        return find(id)
    }

    @DELETE
    @Path("/{id}")
    fun delete(@PathParam("id") id: Int) = handlers.delete(id)

    private fun find(id: Int) = queries.find(id) ?: throw NotFoundException(Problem("assignment.not_found", null, "Brak przypisania $id."))
}
