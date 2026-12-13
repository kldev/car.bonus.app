package pl.ambit.calculations.api

import jakarta.ws.rs.DELETE
import jakarta.ws.rs.GET
import jakarta.ws.rs.POST
import jakarta.ws.rs.PUT
import jakarta.ws.rs.Path
import jakarta.ws.rs.PathParam
import jakarta.ws.rs.core.Response
import java.net.URI
import pl.ambit.calculations.application.port.ProjectItem
import pl.ambit.calculations.application.port.ProjectQueries
import pl.ambit.calculations.application.staff.ProjectHandlers
import pl.ambit.calculations.domain.NotFoundException
import pl.ambit.calculations.domain.Problem
import pl.ambit.calculations.domain.staff.ProjectPolicy

data class ProjectRequest(val code: String? = null, val name: String? = null)

data class ProjectRenameRequest(val name: String? = null)

/** Projekty: kod nadaje człowiek (PRJ-A), zmienić można tylko nazwę; usunięcie tylko bez przypisań. */
@Path("/api/projects")
class ProjectResource(
    private val handlers: ProjectHandlers,
    private val queries: ProjectQueries,
) {
    @GET
    fun list(): List<ProjectItem> = queries.list()

    @GET
    @Path("/{code}")
    fun get(@PathParam("code") code: String): ProjectItem = find(code)

    /** 201; 409 project.exists, gdy kod jest zajęty. Kod zapisywany wielkimi literami. */
    @POST
    fun create(request: ProjectRequest?): Response {
        val code = handlers.create(request?.code, request?.name)
        return Response.created(URI.create("/api/projects/$code")).entity(find(code)).build()
    }

    @PUT
    @Path("/{code}")
    fun rename(@PathParam("code") code: String, request: ProjectRenameRequest?): ProjectItem {
        handlers.rename(code, request?.name)
        return find(code)
    }

    /** 204; 409 project.in_use, gdy projekt ma przypisania. */
    @DELETE
    @Path("/{code}")
    fun delete(@PathParam("code") code: String) = handlers.delete(code)

    private fun find(code: String): ProjectItem {
        val normalized = ProjectPolicy.normalizeCode(code)
        return queries.find(normalized) ?: throw NotFoundException(Problem("project.not_found", null, "Brak projektu $normalized."))
    }
}
