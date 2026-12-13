package pl.ambit.calculations.api

import jakarta.validation.Valid
import jakarta.validation.constraints.NotNull
import jakarta.ws.rs.DELETE
import jakarta.ws.rs.GET
import jakarta.ws.rs.PUT
import jakarta.ws.rs.Path
import jakarta.ws.rs.PathParam
import jakarta.ws.rs.core.Response
import java.net.URI
import pl.ambit.calculations.application.carstatus.DeleteCarStatusHandler
import pl.ambit.calculations.application.carstatus.SetCarStatus
import pl.ambit.calculations.application.carstatus.SetCarStatusHandler
import pl.ambit.calculations.application.port.CarStatusPeriodItem
import pl.ambit.calculations.application.port.CarStatusQueries
import pl.ambit.calculations.domain.carbonus.CarCode

/** Pola nullable: Jackson tworzy obiekt przed walidacją; po @Valid requireNotNull jest bezpieczne. */
data class CarStatusRequest(@field:NotNull val carCode: CarCode?, val plateNo: String? = null)

/** Stan auta: operator zapisuje zmianę "od dnia", okresy od - do liczy widok. */
@Path("/api/employees/{employeeId}/car-status")
class CarStatusResource(
    private val set: SetCarStatusHandler,
    private val delete: DeleteCarStatusHandler,
    private val queries: CarStatusQueries,
) {
    /** Okresy wyliczone ze zmian (widok hr.car_status_periods). */
    @GET
    fun periods(@PathParam("employeeId") employeeId: Int): List<CarStatusPeriodItem> = queries.periods(employeeId)

    /** 201 nowa zmiana, 204 poprawka wpisu z tą samą datą; sięga zamkniętego miesiąca = 409. */
    @PUT
    @Path("/{effectiveFrom}")
    fun set(
        @PathParam("employeeId") employeeId: Int,
        @PathParam("effectiveFrom") effectiveFrom: String,
        @Valid request: CarStatusRequest,
    ): Response {
        val from = parseDate(effectiveFrom, "#/effectiveFrom")
        val created = set.handle(SetCarStatus(employeeId, from, requireNotNull(request.carCode), request.plateNo))
        return if (created) {
            Response.created(URI.create("/api/employees/$employeeId/car-status/$from")).build()
        } else {
            Response.noContent().build()
        }
    }

    @DELETE
    @Path("/{effectiveFrom}")
    fun delete(@PathParam("employeeId") employeeId: Int, @PathParam("effectiveFrom") effectiveFrom: String) =
        delete.handle(employeeId, parseDate(effectiveFrom, "#/effectiveFrom"))
}
