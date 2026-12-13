package pl.ambit.calculations.api

import jakarta.ws.rs.core.Response
import org.jboss.resteasy.reactive.server.ServerExceptionMapper
import pl.ambit.calculations.domain.ConflictException
import pl.ambit.calculations.domain.DomainException
import pl.ambit.calculations.domain.InvalidDataException
import pl.ambit.calculations.domain.MissingConfigurationException
import pl.ambit.calculations.domain.NotFoundException
import pl.ambit.calculations.domain.Problem

data class ProblemDetails(
    val type: String = "about:blank",
    val title: String,
    val status: Int,
    val problems: List<Problem>,
)

/** Wyjątki domeny → application/problem+json ze stabilnymi kodami (zamiast numerów 501xx z T-SQL). */
class DomainExceptionMapper {
    @ServerExceptionMapper
    fun map(e: DomainException): Response {
        val (status, title) = when (e) {
            is InvalidDataException -> 400 to "Niepoprawne dane"
            is NotFoundException -> 404 to "Nie znaleziono"
            is ConflictException -> 409 to "Operacja niedozwolona w tym stanie"
            is MissingConfigurationException -> 422 to "Brak konfiguracji do wyliczenia"
        }
        return Response.status(status)
            .type("application/problem+json")
            .entity(ProblemDetails(title = title, status = status, problems = e.problems))
            .build()
    }
}
