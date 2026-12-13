using Calculations.Domain.CarBonus;
using Calculations.Domain.Staff;
using static Calculations.Domain.Tests.CarBonus.ArticleData;

namespace Calculations.Domain.Tests.Staff;

public sealed class StaffPoliciesTests
{
    private static Assignment A(string start, string? end, int employeeId = 1, string project = "PRJ-A") =>
        new(employeeId, project, D(start), end is null ? null : D(end));

    [Fact]
    public void Full_name_is_trimmed_empty_and_too_long_are_refused()
    {
        Assert.Equal("Ewa Nowak", EmployeePolicy.ValidateName("  Ewa Nowak ").Ok());
        Assert.Equal("employee.name_required", EmployeePolicy.ValidateName("   ").Failure().Is<InvalidData>().Problems.Single().Code);
        Assert.Equal(
            "employee.name_too_long",
            EmployeePolicy.ValidateName(new string('x', 201)).Failure().Is<InvalidData>().Problems.Single().Code
        );
    }

    [Fact]
    public void Project_code_is_upper_cased_bad_code_and_missing_name_reported_together()
    {
        Assert.Equal(new Project("PRJ-X1", "Nowy"), ProjectPolicy.Validate(" prj-x1 ", " Nowy ").Ok());
        var e = ProjectPolicy.Validate("P_1", "").Failure().Is<InvalidData>();
        Assert.Equal(["project.code_invalid", "project.name_required"], e.Problems.Select(p => p.Code));
        Assert.Equal(["#/code", "#/name"], e.Problems.Select(p => p.Pointer));
    }

    [Fact]
    public void Assignment_needs_employee_project_and_start_end_not_before_start()
    {
        var missing = AssignmentPolicy.Validate(null, " ", null, null).Failure().Is<InvalidData>();
        Assert.Equal(
            ["assignment.employee_required", "assignment.project_required", "assignment.start_required"],
            missing.Problems.Select(p => p.Code)
        );

        var reversed = AssignmentPolicy.Validate(1, "PRJ-A", D("2026-11-10"), D("2026-11-09")).Failure().Is<InvalidData>();
        Assert.Equal("assignment.end_before_start", reversed.Problems.Single().Code);

        Assert.Equal(
            A("2026-11-10", "2026-11-10", project: "PRJ-B"),
            AssignmentPolicy.Validate(1, "prj-b", D("2026-11-10"), D("2026-11-10")).Ok()
        );
    }

    [Fact]
    public void Open_ended_assignment_touches_every_closed_month_from_its_start()
    {
        YearMonth[] closed = [new(2026, 11), new(2027, 3)];
        var e = AssignmentPolicy.EnsureMonthsOpen(closed, "Przypisanie", null, A("2026-12-01", null)).Failure().Is<Conflict>();
        Assert.Equal("Przypisanie dotyka zamkniętego miesiąca 2027-03 - najpierw ponowne otwarcie miesiąca.", e.Problems.Single().Detail);
    }

    [Fact]
    public void Period_between_closed_months_is_allowed() =>
        AssignmentPolicy
            .EnsureMonthsOpen([new YearMonth(2026, 11), new YearMonth(2027, 3)], "Przypisanie", null, A("2026-12-01", "2027-02-28"))
            .Ok();

    [Fact]
    public void Ending_an_open_ended_assignment_after_a_closed_month_is_allowed()
    {
        YearMonth[] closed = [new(2026, 11)];
        var open = A("2026-10-01", null);
        AssignmentPolicy.EnsureMonthsOpen(closed, "Zmiana przypisania", open, A("2026-10-01", "2026-12-15")).Ok();
        // an end inside a closed month takes days out of it
        var e = AssignmentPolicy
            .EnsureMonthsOpen(closed, "Zmiana przypisania", open, A("2026-10-01", "2026-11-15"))
            .Failure()
            .Is<Conflict>();
        Assert.Equal(
            "Zmiana przypisania dotyka zamkniętego miesiąca 2026-11 - najpierw ponowne otwarcie miesiąca.",
            e.Problems.Single().Detail
        );
    }

    [Fact]
    public void Moving_to_another_project_in_a_closed_month_is_refused() =>
        AssignmentPolicy
            .EnsureMonthsOpen(
                [new YearMonth(2026, 11)],
                "Zmiana przypisania",
                A("2026-11-01", null),
                A("2026-11-01", null, project: "PRJ-B")
            )
            .Failure()
            .Is<Conflict>();

    [Fact]
    public void Change_checks_both_the_old_and_the_new_period()
    {
        var old = A("2026-11-20", "2026-12-31");
        var moved = A("2026-12-01", "2026-12-31");
        // the new period skips November but the old one was in it: the change would take days out of a closed month
        var e = AssignmentPolicy.EnsureMonthsOpen([new YearMonth(2026, 11)], "Zmiana przypisania", old, moved).Failure().Is<Conflict>();
        Assert.Equal("assignment.closed_month", e.Problems.Single().Code);
        Assert.Equal(new YearMonth(2026, 11), AssignmentPolicy.FirstMonth(old, moved));
    }

    [Fact]
    public void Overlapping_periods_of_the_same_employee_on_the_same_project_are_refused()
    {
        StoredAssignment[] existing = [new(7, A("2026-11-01", "2026-11-20"))];
        var e = AssignmentPolicy.EnsureNoOverlap(A("2026-11-20", null), existing).Failure().Is<Conflict>();
        Assert.Equal("assignment.overlap", e.Problems.Single().Code);

        AssignmentPolicy.EnsureNoOverlap(A("2026-11-21", null), existing).Ok();
        AssignmentPolicy.EnsureNoOverlap(A("2026-11-10", null, project: "PRJ-B"), existing).Ok();
        AssignmentPolicy.EnsureNoOverlap(A("2026-11-10", null, employeeId: 2), existing).Ok();
    }
}
