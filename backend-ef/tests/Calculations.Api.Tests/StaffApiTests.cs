using System.Net;
using Calculations.Api.Common;

namespace Calculations.Api.Tests;

/// <summary>
/// Employees, projects, assignments and car status through REST on a real SQL Server - the counterpart of StaffApiTest
/// in the Quarkus backend. Every test makes its own employees and projects and works in 2030, so the article's
/// results checked by <see cref="CarBonusApiTests"/> stay as they are.
/// </summary>
[Collection(ApiTestGroup.Name)]
public sealed class StaffApiTests(ApiFactory api)
{
    private readonly HttpClient _client = api.CreateClient();
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task An_employee_is_added_renamed_and_deleted()
    {
        var response = await _client.PostJsonAsync(ApiEndpoints.Employees.Create, new { fullName = "  Ewa Nowak  " });
        var created = await response.ReadAsync(HttpStatusCode.Created);
        var id = created.Id();
        Assert.Equal(ApiEndpoints.Employees.Of(id), response.Headers.Location?.OriginalString);
        Assert.Equal("Ewa Nowak", created.Text("fullName"));
        Assert.Equal("0", created.Text("assignmentCount"));

        var renamed = await (await _client.PutAsJsonAsync(ApiEndpoints.Employees.Of(id), new { fullName = "Ewa Kowalska" }, Ct)).ReadAsync(
            HttpStatusCode.OK
        );
        Assert.Equal("Ewa Kowalska", renamed.Text("fullName"));

        Assert.Equal(HttpStatusCode.NoContent, (await _client.DeleteAsync(ApiEndpoints.Employees.Of(id), Ct)).StatusCode);
        await (await _client.GetAsync(ApiEndpoints.Employees.Of(id), Ct)).ProblemAsync(HttpStatusCode.NotFound, "employee.not_found");
    }

    [Fact]
    public async Task A_name_is_required_before_the_employee_is_looked_up()
    {
        await (await _client.PostJsonAsync(ApiEndpoints.Employees.Create, new { fullName = "   " })).ProblemAsync(
            HttpStatusCode.BadRequest,
            "employee.name_required"
        );
        await (await _client.PutAsJsonAsync(ApiEndpoints.Employees.Of(999), new { }, Ct)).ProblemAsync(
            HttpStatusCode.BadRequest,
            "employee.name_required"
        );
        await (await _client.PutAsJsonAsync(ApiEndpoints.Employees.Of(999), new { fullName = "Nikt" }, Ct)).ProblemAsync(
            HttpStatusCode.NotFound,
            "employee.not_found"
        );
    }

    [Fact]
    public async Task An_employee_with_history_is_not_deleted()
    {
        await (await _client.DeleteAsync(ApiEndpoints.Employees.Of(1), Ct)).ProblemAsync(HttpStatusCode.Conflict, "employee.in_use");
    }

    [Fact]
    public async Task A_project_code_is_saved_in_capital_letters_and_used_only_once()
    {
        var response = await _client.PostJsonAsync(ApiEndpoints.Projects.Create, new { code = " t1-proj ", name = "Projekt testowy" });
        var created = await response.ReadAsync(HttpStatusCode.Created);
        Assert.Equal("T1-PROJ", created.Text("code"));
        Assert.Equal(ApiEndpoints.Projects.Of("T1-PROJ"), response.Headers.Location?.OriginalString);
        Assert.Equal("app", created.Text("createdBy"));

        await (await _client.PostJsonAsync(ApiEndpoints.Projects.Create, new { code = "T1-PROJ", name = "Drugi raz" })).ProblemAsync(
            HttpStatusCode.Conflict,
            "project.exists"
        );
        var renamed = await (await _client.PutAsJsonAsync(ApiEndpoints.Projects.Of("t1-proj"), new { name = "Nowa nazwa" }, Ct)).ReadAsync(
            HttpStatusCode.OK
        );
        Assert.Equal("Nowa nazwa", renamed.Text("name"));
        Assert.Equal(HttpStatusCode.NoContent, (await _client.DeleteAsync(ApiEndpoints.Projects.Of("T1-PROJ"), Ct)).StatusCode);
        await (await _client.GetAsync(ApiEndpoints.Projects.Of("T1-PROJ"), Ct)).ProblemAsync(HttpStatusCode.NotFound, "project.not_found");
    }

    [Fact]
    public async Task A_wrong_project_reports_every_problem_and_a_used_one_is_not_deleted()
    {
        var body = await (await _client.PostJsonAsync(ApiEndpoints.Projects.Create, new { code = "a b", name = "" })).ReadAsync(
            HttpStatusCode.BadRequest
        );
        Assert.Equal(["project.code_invalid", "project.name_required"], body.GetProperty("problems").Texts("code"));

        await (await _client.DeleteAsync(ApiEndpoints.Projects.Of("PRJ-A"), Ct)).ProblemAsync(HttpStatusCode.Conflict, "project.in_use");
    }

    [Fact]
    public async Task Assignments_of_one_employee_on_one_project_do_not_overlap()
    {
        var employee = await NewEmployeeAsync("Test Nakładanie");
        await NewProjectAsync("T2-OVER");

        var response = await _client.PostJsonAsync(
            ApiEndpoints.Assignments.Create,
            new
            {
                employeeId = employee,
                projectCode = "t2-over",
                startDate = "2030-01-01",
                endDate = (string?)null,
            }
        );
        var created = await response.ReadAsync(HttpStatusCode.Created);
        Assert.Equal("T2-OVER", created.Text("projectCode"));
        Assert.Equal("null", created.Text("endDate"));
        Assert.Equal(ApiEndpoints.Assignments.Of(created.Id()), response.Headers.Location?.OriginalString);

        await (
            await _client.PostJsonAsync(
                ApiEndpoints.Assignments.Create,
                new
                {
                    employeeId = employee,
                    projectCode = "T2-OVER",
                    startDate = "2030-06-01",
                    endDate = "2030-06-30",
                }
            )
        ).ProblemAsync(HttpStatusCode.Conflict, "assignment.overlap");

        var ended = await (
            await _client.PutAsJsonAsync(
                ApiEndpoints.Assignments.Of(created.Id()),
                new
                {
                    employeeId = employee,
                    projectCode = "T2-OVER",
                    startDate = "2030-01-01",
                    endDate = "2030-05-31",
                },
                Ct
            )
        ).ReadAsync(HttpStatusCode.OK);
        Assert.Equal("2030-05-31", ended.Text("endDate"));

        var ofProject = await (await _client.GetAsync(ApiEndpoints.Assignments.List + "?projectCode=t2-over", Ct)).ReadAsync(
            HttpStatusCode.OK
        );
        Assert.Equal([created.Text("id")], ofProject.Texts("id"));
    }

    [Fact]
    public async Task Assignment_data_is_checked_before_the_database()
    {
        var body = await (await _client.PostJsonAsync(ApiEndpoints.Assignments.Create, new { })).ReadAsync(HttpStatusCode.BadRequest);
        Assert.Equal(
            ["assignment.employee_required", "assignment.project_required", "assignment.start_required"],
            body.GetProperty("problems").Texts("code")
        );

        var date = await (
            await _client.PostJsonAsync(
                ApiEndpoints.Assignments.Create,
                new
                {
                    employeeId = 1,
                    projectCode = "PRJ-A",
                    startDate = "2030-13-01",
                }
            )
        ).ReadAsync(HttpStatusCode.BadRequest);
        Assert.Equal("date.invalid", date.GetProperty("problems")[0].Text("code"));
        Assert.Equal("#/startDate", date.GetProperty("problems")[0].Text("pointer"));

        await (
            await _client.PostJsonAsync(
                ApiEndpoints.Assignments.Create,
                new
                {
                    employeeId = 1,
                    projectCode = "NOPE",
                    startDate = "2030-01-01",
                }
            )
        ).ProblemAsync(HttpStatusCode.NotFound, "project.not_found");
    }

    [Fact]
    public async Task A_car_status_change_is_created_then_corrected_then_deleted()
    {
        var employee = await NewEmployeeAsync("Test Auto");
        var path = ApiEndpoints.CarStatus.ChangeOf(employee, "2030-02-03");

        var created = await _client.PutAsJsonAsync(path, new { carCode = "NONE" }, Ct);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.Equal(path, created.Headers.Location?.OriginalString);
        var corrected = await _client.PutAsJsonAsync(path, new { carCode = "COMPANY_CAR", plateNo = " we 111aa " }, Ct);
        Assert.Equal(HttpStatusCode.NoContent, corrected.StatusCode);

        var periods = await (await _client.GetAsync(ApiEndpoints.CarStatus.PeriodsOf(employee), Ct)).ReadAsync(HttpStatusCode.OK);
        Assert.Equal(["COMPANY_CAR"], periods.Texts("carCode"));
        Assert.Equal(["we 111aa"], periods.Texts("plateNo"));
        Assert.Equal(["null"], periods.Texts("validTo"));

        Assert.Equal(HttpStatusCode.NoContent, (await _client.DeleteAsync(path, Ct)).StatusCode);
        await (await _client.DeleteAsync(path, Ct)).ProblemAsync(HttpStatusCode.NotFound, "car_status.not_found");
    }

    [Fact]
    public async Task A_car_status_without_a_code_is_a_constraint_violation_like_in_quarkus()
    {
        var response = await _client.PutAsJsonAsync(ApiEndpoints.CarStatus.ChangeOf(1, "2030-02-03"), new { plateNo = "WE 1" }, Ct);
        var body = await response.ReadAsync(HttpStatusCode.BadRequest);
        Assert.Equal("Constraint Violation", body.Text("title"));
        Assert.Equal("set.request.carCode", body.GetProperty("violations")[0].Text("field"));

        await (await _client.PutAsJsonAsync(ApiEndpoints.CarStatus.ChangeOf(1, "2030-02-30"), new { carCode = "NONE" }, Ct)).ProblemAsync(
            HttpStatusCode.BadRequest,
            "date.invalid"
        );
        await (
            await _client.PutAsJsonAsync(ApiEndpoints.CarStatus.ChangeOf(1, "2030-02-03"), new { carCode = "OWN_CAR" }, Ct)
        ).ProblemAsync(HttpStatusCode.BadRequest, "car_status.plate_required");
    }

    [Fact]
    public async Task A_closed_month_keeps_its_assignments_and_car_statuses()
    {
        var employee = await NewEmployeeAsync("Test Zamknięty");
        await NewProjectAsync("T3-CLOSED");
        var assignment = (
            await (
                await _client.PostJsonAsync(
                    ApiEndpoints.Assignments.Create,
                    new
                    {
                        employeeId = employee,
                        projectCode = "T3-CLOSED",
                        startDate = "2030-03-01",
                        endDate = (string?)null,
                    }
                )
            ).ReadAsync(HttpStatusCode.Created)
        ).Id();
        await (await _client.PostAsync(ApiEndpoints.CarBonus.CalculateOf("2030-03"), null, Ct)).ReadAsync(HttpStatusCode.OK);
        Assert.Equal(
            HttpStatusCode.NoContent,
            (await _client.PostAsync(ApiEndpoints.PayrollMonths.CloseOf("2030-03"), null, Ct)).StatusCode
        );

        await (
            await _client.PutAsJsonAsync(ApiEndpoints.CarStatus.ChangeOf(employee, "2030-03-15"), new { carCode = "NONE" }, Ct)
        ).ProblemAsync(HttpStatusCode.Conflict, "car_status.closed_month");
        await (await _client.DeleteAsync(ApiEndpoints.Assignments.Of(assignment), Ct)).ProblemAsync(
            HttpStatusCode.Conflict,
            "assignment.closed_month"
        );
        await (
            await _client.PutAsJsonAsync(
                ApiEndpoints.Assignments.Of(assignment),
                new
                {
                    employeeId = employee,
                    projectCode = "T3-CLOSED",
                    startDate = "2030-03-01",
                    endDate = "2030-03-20",
                },
                Ct
            )
        ).ProblemAsync(HttpStatusCode.Conflict, "assignment.closed_month");

        // ending it after the closed month changes none of its days - allowed
        var ended = await (
            await _client.PutAsJsonAsync(
                ApiEndpoints.Assignments.Of(assignment),
                new
                {
                    employeeId = employee,
                    projectCode = "T3-CLOSED",
                    startDate = "2030-03-01",
                    endDate = "2030-04-30",
                },
                Ct
            )
        ).ReadAsync(HttpStatusCode.OK);
        Assert.Equal("2030-04-30", ended.Text("endDate"));
    }

    private async Task<int> NewEmployeeAsync(string fullName) =>
        (await (await _client.PostJsonAsync(ApiEndpoints.Employees.Create, new { fullName })).ReadAsync(HttpStatusCode.Created)).Id();

    private async Task NewProjectAsync(string code) =>
        await (await _client.PostJsonAsync(ApiEndpoints.Projects.Create, new { code, name = $"Projekt {code}" })).ReadAsync(
            HttpStatusCode.Created
        );
}
