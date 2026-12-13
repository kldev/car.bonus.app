package pl.ambit.calculations.api

import jakarta.validation.Valid
import jakarta.validation.constraints.NotNull
import jakarta.validation.constraints.Size
import jakarta.ws.rs.GET
import jakarta.ws.rs.POST
import jakarta.ws.rs.Path
import jakarta.ws.rs.PathParam
import pl.ambit.calculations.application.payroll.ClosePayrollMonthHandler
import pl.ambit.calculations.application.payroll.ReopenPayrollMonthHandler
import pl.ambit.calculations.application.port.PayrollMonthItem
import pl.ambit.calculations.application.port.PayrollMonthLogItem
import pl.ambit.calculations.application.port.PayrollMonthQueries

/** Długość powodu (min. 10 znaków) sprawdza domena; tu tylko obecność i limit kolumny. */
data class ReopenRequest(@field:NotNull @field:Size(max = 400) val reason: String?)

@Path("/api/payroll-months")
class PayrollMonthResource(
    private val close: ClosePayrollMonthHandler,
    private val reopen: ReopenPayrollMonthHandler,
    private val queries: PayrollMonthQueries,
) {
    @GET
    fun list(): List<PayrollMonthItem> = queries.list()

    @GET
    @Path("/{month}/log")
    fun log(@PathParam("month") month: String): List<PayrollMonthLogItem> = queries.log(parseMonth(month))

    /** 204; nieliczony albo już zamknięty = 409. */
    @POST
    @Path("/{month}/close")
    fun close(@PathParam("month") month: String) = close.handle(parseMonth(month))

    /** 204; bez powodu = 400, niezamknięty = 409. */
    @POST
    @Path("/{month}/reopen")
    fun reopen(@PathParam("month") month: String, @Valid request: ReopenRequest) = reopen.handle(parseMonth(month), request.reason)
}
