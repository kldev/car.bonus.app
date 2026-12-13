namespace Calculations.Domain.Staff;

/// <summary>Missing employees, projects, assignments and car status changes - the same codes and texts as the Quarkus backend.</summary>
public static class StaffProblems
{
    public static Failure EmployeeNotFound(int employeeId) =>
        Fail.NotFound(new Problem("employee.not_found", "#/employeeId", $"Brak pracownika {employeeId}."));

    /// <summary><paramref name="field"/> - set when the code came in the body (an assignment), not in the path.</summary>
    public static Failure ProjectNotFound(string code, string? field = null) =>
        Fail.NotFound(new Problem("project.not_found", field, $"Brak projektu {code}."));

    public static Failure AssignmentNotFound(int id) => Fail.NotFound(new Problem("assignment.not_found", null, $"Brak przypisania {id}."));

    public static Failure CarStatusNotFound(int employeeId, DateOnly effectiveFrom) =>
        Fail.NotFound(
            new Problem("car_status.not_found", null, $"Brak zmiany stanu auta pracownika {employeeId} od {effectiveFrom.Iso()}.")
        );
}
