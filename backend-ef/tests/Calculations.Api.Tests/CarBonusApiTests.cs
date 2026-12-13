using System.Net;
using Calculations.Api.Common;

namespace Calculations.Api.Tests;

/// <summary>
/// The article's scenario through REST on a real SQL Server - the counterpart of CarBonusApiTest in the Quarkus backend.
/// Every test works on its own month, so the tests do not depend on each other's order:
/// 2026-11 calculation, 2026-12 preview only, 2026-10 close/reopen, 2036-01 missing calendar, 2027-01 never calculated.
/// </summary>
[Collection(ApiTestGroup.Name)]
public sealed class CarBonusApiTests(ApiFactory api)
{
    private readonly HttpClient _client = api.CreateClient();
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Preview_of_annas_december_has_21_days_at_6_and_saves_nothing()
    {
        var days = await (await _client.GetAsync(ApiEndpoints.CarBonus.PreviewOf("2026-12") + "?employeeId=1", Ct)).ReadAsync(
            HttpStatusCode.OK
        );

        Assert.Equal(21, days.GetArrayLength());
        Assert.Equal("2026-12-01", days[0].Text("date"));
        Assert.Equal("OWN_CAR", days[0].Text("carCode"));
        Assert.Equal("6.00", days[0].Text("amountEur"));
        var saved = await (await _client.GetAsync(ApiEndpoints.CarBonus.MonthOf("2026-12"), Ct)).ReadAsync(HttpStatusCode.OK);
        Assert.Equal(0, saved.GetArrayLength());
    }

    [Fact]
    public async Task Calculating_november_gives_anna_100_bartek_12_celina_0_and_no_darek()
    {
        var result = await (await _client.PostAsync(ApiEndpoints.CarBonus.CalculateOf("2026-11-15"), null, Ct)).ReadAsync(
            HttpStatusCode.OK
        );

        Assert.Equal(["1", "2", "3"], result.Texts("employeeId"));
        Assert.Equal(["Anna", "Bartek", "Celina"], result.Texts("fullName"));
        Assert.Equal(["20", "20", "4"], result.Texts("projectDays"));
        Assert.Equal(["100.00", "12.00", "0.00"], result.Texts("totalEur"));
        Assert.Equal("9", result[1].Text("ownCarDays"));
        Assert.Equal("11", result[1].Text("companyCarDays"));
        Assert.Equal("app", result[0].Text("calculatedBy"));
        Assert.Equal("false", result[0].Text("closed"));
        Assert.Equal("2026-11", result[0].Text("month"));

        var days = await (await _client.GetAsync(ApiEndpoints.CarBonus.DaysOf("2026-11", 2), Ct)).ReadAsync(HttpStatusCode.OK);
        Assert.Equal(20, days.GetArrayLength());
        Assert.Equal("2026-11-02", days[0].Text("date"));
        Assert.Equal("5.00", days[0].Text("amountEur"));
        Assert.Equal("COMPANY_CAR", days[19].Text("carCode"));
        Assert.Equal("-3.00", days[19].Text("amountEur"));

        // recalculating replaces the result: same rows, no duplicated days
        var again = await (await _client.PostAsync(ApiEndpoints.CarBonus.CalculateOf("2026-11"), null, Ct)).ReadAsync(HttpStatusCode.OK);
        Assert.Equal(["100.00", "12.00", "0.00"], again.Texts("totalEur"));
        var daysAgain = await (await _client.GetAsync(ApiEndpoints.CarBonus.DaysOf("2026-11", 2), Ct)).ReadAsync(HttpStatusCode.OK);
        Assert.Equal(20, daysAgain.GetArrayLength());
    }

    [Fact]
    public async Task A_closed_month_refuses_changes_until_it_is_reopened_with_a_reason()
    {
        var calculated = await (await _client.PostAsync(ApiEndpoints.CarBonus.CalculateOf("2026-10"), null, Ct)).ReadAsync(
            HttpStatusCode.OK
        );
        var total = calculated
            .EnumerateArray()
            .Sum(e => decimal.Parse(e.Text("totalEur"), System.Globalization.CultureInfo.InvariantCulture));
        Assert.Equal(
            HttpStatusCode.NoContent,
            (await _client.PostAsync(ApiEndpoints.PayrollMonths.CloseOf("2026-10"), null, Ct)).StatusCode
        );

        await (await _client.PostAsync(ApiEndpoints.CarBonus.CalculateOf("2026-10"), null, Ct)).ProblemAsync(
            HttpStatusCode.Conflict,
            "payroll_month.closed"
        );
        await (await _client.PostAsync(ApiEndpoints.PayrollMonths.CloseOf("2026-10"), null, Ct)).ProblemAsync(
            HttpStatusCode.Conflict,
            "payroll_month.already_closed"
        );
        await (await _client.PostJsonAsync(ApiEndpoints.PayrollMonths.ReopenOf("2026-10"), new { reason = "bo tak" })).ProblemAsync(
            HttpStatusCode.BadRequest,
            "payroll_month.reopen_reason_required"
        );
        var month = await (await _client.GetAsync(ApiEndpoints.CarBonus.MonthOf("2026-10"), Ct)).ReadAsync(HttpStatusCode.OK);
        Assert.Equal("true", month[0].Text("closed"));

        var reopened = await _client.PostJsonAsync(
            ApiEndpoints.PayrollMonths.ReopenOf("2026-10"),
            new { reason = "Korekta: przeliczenie Anny" }
        );
        Assert.Equal(HttpStatusCode.NoContent, reopened.StatusCode);
        await (await _client.PostAsync(ApiEndpoints.CarBonus.CalculateOf("2026-10") + "?employeeId=1", null, Ct)).ReadAsync(
            HttpStatusCode.OK
        );
        Assert.Equal(
            HttpStatusCode.NoContent,
            (await _client.PostAsync(ApiEndpoints.PayrollMonths.CloseOf("2026-10"), null, Ct)).StatusCode
        );

        var log = await (await _client.GetAsync(ApiEndpoints.PayrollMonths.LogOf("2026-10"), Ct)).ReadAsync(HttpStatusCode.OK);
        Assert.Equal(["calculated", "closed", "reopened", "calculated", "closed"], log.Texts("action"));
        var summary =
            $"pracowników: {calculated.GetArrayLength()}, suma EUR: {total.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)}";
        Assert.Equal(summary, log[1].Text("detail"));
        Assert.Equal("Korekta: przeliczenie Anny", log[2].Text("detail"));
        Assert.Equal("pracowników: 1, tylko employee_id = 1", log[3].Text("detail"));

        var months = await (await _client.GetAsync(ApiEndpoints.PayrollMonths.List, Ct)).ReadAsync(HttpStatusCode.OK);
        var october = months.EnumerateArray().Single(m => m.Text("month") == "2026-10");
        Assert.Equal("true", october.Text("closed"));
        Assert.Equal("app", october.Text("closedBy"));
    }

    [Fact]
    public async Task Reopen_body_rules_answer_like_the_quarkus_validator()
    {
        var response = await _client.PostJsonAsync(ApiEndpoints.PayrollMonths.ReopenOf("2026-09"), new { });
        var body = await response.ReadAsync(HttpStatusCode.BadRequest);

        Assert.Equal("Constraint Violation", body.Text("title"));
        Assert.Equal("reopen.request.reason", body.GetProperty("violations")[0].Text("field"));
        Assert.Equal("must not be null", body.GetProperty("violations")[0].Text("message"));
    }

    [Fact]
    public async Task A_missing_calendar_refuses_with_422_and_leaves_no_payroll_month()
    {
        await (await _client.PostAsync(ApiEndpoints.CarBonus.CalculateOf("2036-01"), null, Ct)).ProblemAsync(
            HttpStatusCode.UnprocessableEntity,
            "car_bonus.calendar_missing"
        );

        // the refusal rolled back the payroll month row created at the start of the calculation
        var months = await (await _client.GetAsync(ApiEndpoints.PayrollMonths.List, Ct)).ReadAsync(HttpStatusCode.OK);
        Assert.DoesNotContain("2036-01", months.Texts("month"));
    }

    [Fact]
    public async Task Bad_month_and_never_calculated_month_are_refused()
    {
        await (await _client.GetAsync(ApiEndpoints.CarBonus.MonthOf("listopad"), Ct)).ProblemAsync(
            HttpStatusCode.BadRequest,
            "month.invalid"
        );
        await (await _client.PostAsync(ApiEndpoints.PayrollMonths.CloseOf("2027-01"), null, Ct)).ProblemAsync(
            HttpStatusCode.Conflict,
            "payroll_month.not_calculated"
        );
    }
}
