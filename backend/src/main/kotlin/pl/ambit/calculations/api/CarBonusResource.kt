package pl.ambit.calculations.api

import jakarta.ws.rs.DefaultValue
import jakarta.ws.rs.GET
import jakarta.ws.rs.POST
import jakarta.ws.rs.Path
import jakarta.ws.rs.PathParam
import jakarta.ws.rs.QueryParam
import pl.ambit.calculations.application.carbonus.CalculateCarBonus
import pl.ambit.calculations.application.carbonus.CalculateCarBonusHandler
import pl.ambit.calculations.application.carbonus.PreviewCarBonusHandler
import pl.ambit.calculations.application.port.CarBonusDayItem
import pl.ambit.calculations.application.port.CarBonusMonthItem
import pl.ambit.calculations.application.port.CarBonusQueries
import pl.ambit.calculations.domain.carbonus.CarBonusDay

/** Bonus / potrącenie za auto. {month} = RRRR-MM albo dowolny dzień miesiąca. */
@Path("/api/car-bonus/{month}")
class CarBonusResource(
    private val calculate: CalculateCarBonusHandler,
    private val preview: PreviewCarBonusHandler,
    private val queries: CarBonusQueries,
) {
    /** Zapisany wynik miesiąca (widok hr.car_bonus_month_list). */
    @GET
    fun months(@PathParam("month") month: String, @QueryParam("employeeId") employeeId: Int?): List<CarBonusMonthItem> =
        queries.months(parseMonth(month), employeeId)

    /** Liczy i zapisuje miesiąc (albo jednego pracownika); zwraca zapisany wynik. Zamknięty miesiąc = 409. */
    @POST
    @Path("/calculate")
    fun calculate(
        @PathParam("month") month: String,
        @QueryParam("employeeId") employeeId: Int?,
        @QueryParam("workingDaysOnly") @DefaultValue("true") workingDaysOnly: Boolean,
    ): List<CarBonusMonthItem> = calculate.handle(CalculateCarBonus(parseMonth(month), employeeId, workingDaysOnly))

    /** Podgląd dzień po dniu bez zapisu; brak stawki = amountEur null. */
    @GET
    @Path("/preview")
    fun preview(
        @PathParam("month") month: String,
        @QueryParam("employeeId") employeeId: Int?,
        @QueryParam("workingDaysOnly") @DefaultValue("true") workingDaysOnly: Boolean,
    ): List<CarBonusDay> = preview.handle(CalculateCarBonus(parseMonth(month), employeeId, workingDaysOnly))

    /** Zapisane dni pracownika - reklamacja "czemu tyle" bez przeliczania. */
    @GET
    @Path("/employees/{employeeId}/days")
    fun days(@PathParam("month") month: String, @PathParam("employeeId") employeeId: Int): List<CarBonusDayItem> =
        queries.days(parseMonth(month), employeeId)
}
