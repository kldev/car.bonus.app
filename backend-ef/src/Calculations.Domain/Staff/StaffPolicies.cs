using System.Text.RegularExpressions;
using Calculations.Domain.CarBonus;

namespace Calculations.Domain.Staff;

/// <summary>Employee: full name trimmed, not empty, up to 200 characters.</summary>
public static class EmployeePolicy
{
    private const int NameMaxLength = 200;

    public static Result<string> ValidateName(string? fullName)
    {
        var name = fullName?.Trim() ?? "";
        if (name.Length == 0)
            return Fail.Invalid(new Problem("employee.name_required", "#/fullName", "Podaj imię i nazwisko."));
        if (name.Length > NameMaxLength)
            return Fail.Invalid(
                new Problem("employee.name_too_long", "#/fullName", $"Imię i nazwisko ma najwyżej {NameMaxLength} znaków.")
            );
        return name;
    }

    /// <summary>Only an employee with no history can be deleted: assignments, car statuses and results stay with them.</summary>
    public static Result<Done> EnsureDeletable(int employeeId, bool used) =>
        used
            ? Fail.Conflict(
                new Problem(
                    "employee.in_use",
                    null,
                    $"Pracownik {employeeId} ma przypisania, stany auta albo wyniki - nie można go usunąć."
                )
            )
            : Done.Value;
}

public sealed record Project(string Code, string Name);

/// <summary>Project: a person picks the code (capital letters, digits, hyphen, 2-20 characters), the name works like an employee's.</summary>
public static partial class ProjectPolicy
{
    private const int CodeMaxLength = 20;
    private const int NameMaxLength = 200;

    /// <summary>Code from a path or a request: trimmed and upper-cased ("prj-a" = "PRJ-A").</summary>
    public static string NormalizeCode(string? code) => code?.Trim().ToUpperInvariant() ?? "";

    public static Result<Project> Validate(string? code, string? name)
    {
        var normalized = NormalizeCode(code);
        var problems = new List<Problem>();
        if (!CodePattern().IsMatch(normalized))
        {
            problems.Add(
                new Problem(
                    "project.code_invalid",
                    "#/code",
                    $"Kod projektu: 2-{CodeMaxLength} znaków, litery A-Z, cyfry i myślnik (np. PRJ-A)."
                )
            );
        }
        if (NameProblem(name) is { } nameProblem)
            problems.Add(nameProblem);

        if (problems.Count > 0)
            return Fail.Invalid(problems);
        return new Project(normalized, name!.Trim());
    }

    public static Result<string> ValidateName(string? name) => NameProblem(name) is { } problem ? Fail.Invalid(problem) : name!.Trim();

    public static Result<Done> EnsureNew(string code, bool exists) =>
        exists ? Fail.Conflict(new Problem("project.exists", "#/code", $"Projekt {code} już istnieje.")) : Done.Value;

    public static Result<Done> EnsureDeletable(string code, bool used) =>
        used ? Fail.Conflict(new Problem("project.in_use", null, $"Projekt {code} ma przypisania - najpierw je usuń.")) : Done.Value;

    private static Problem? NameProblem(string? name)
    {
        var trimmed = name?.Trim() ?? "";
        if (trimmed.Length == 0)
            return new Problem("project.name_required", "#/name", "Podaj nazwę projektu.");
        if (trimmed.Length > NameMaxLength)
            return new Problem("project.name_too_long", "#/name", $"Nazwa projektu ma najwyżej {NameMaxLength} znaków.");
        return null;
    }

    [GeneratedRegex("^[A-Z0-9-]{2,20}$")]
    private static partial Regex CodePattern();
}

/// <summary>A stored assignment: <see cref="Id"/> + the data the calculation uses.</summary>
public sealed record StoredAssignment(int Id, Assignment Assignment);

/// <summary>
/// Assignment of an employee to a project, dates inclusive, no end = open-ended.
/// Assignments decide the project days, so one may not change a closed (paid) month.
/// What counts is a change of days in that month, not merely touching it: ending an open-ended assignment after
/// a closed month is allowed, shortening it so that days leave the month is not. Checked under the month row locks.
/// </summary>
public static class AssignmentPolicy
{
    public static Result<Assignment> Validate(int? employeeId, string? projectCode, DateOnly? startDate, DateOnly? endDate)
    {
        var code = ProjectPolicy.NormalizeCode(projectCode);
        var problems = new List<Problem>();
        if (employeeId is null or <= 0)
            problems.Add(new Problem("assignment.employee_required", "#/employeeId", "Wybierz pracownika."));
        if (code.Length == 0)
            problems.Add(new Problem("assignment.project_required", "#/projectCode", "Wybierz projekt."));
        if (startDate is null)
            problems.Add(new Problem("assignment.start_required", "#/startDate", "Podaj dzień rozpoczęcia."));
        if (startDate is { } start && endDate is { } end && end < start)
            problems.Add(
                new Problem("assignment.end_before_start", "#/endDate", $"Koniec ({end.Iso()}) jest przed początkiem ({start.Iso()}).")
            );

        if (problems.Count > 0)
            return Fail.Invalid(problems);
        return new Assignment(employeeId!.Value, code, startDate!.Value, endDate);
    }

    /// <summary>The first month the old or the new period touches - closed months are checked from there.</summary>
    public static YearMonth FirstMonth(Assignment? before, Assignment? after) =>
        new[] { before, after }.OfType<Assignment>().Min(a => a.StartDate.PayrollMonth());

    /// <summary>
    /// <paramref name="before"/> - the assignment before the change (null = new), <paramref name="after"/> - after it (null = deleted).
    /// <paramref name="closedMonths"/> - closed months from <see cref="FirstMonth"/>. Refused when the days change in any of them
    /// (another employee, project or day range within the month). <paramref name="action"/> goes into the message.
    /// </summary>
    public static Result<Done> EnsureMonthsOpen(IEnumerable<YearMonth> closedMonths, string action, Assignment? before, Assignment? after)
    {
        foreach (var month in closedMonths.Order())
        {
            if (DaysIn(before, month) != DaysIn(after, month))
            {
                return Fail.Conflict(
                    new Problem(
                        "assignment.closed_month",
                        "#/startDate",
                        $"{action} dotyka zamkniętego miesiąca {month} - najpierw ponowne otwarcie miesiąca."
                    )
                );
            }
        }
        return Done.Value;
    }

    /// <summary>The same assignment (employee + project) cannot have two overlapping periods.</summary>
    public static Result<Done> EnsureNoOverlap(Assignment assignment, IEnumerable<StoredAssignment> others)
    {
        var clash = others.FirstOrDefault(o => Overlaps(o.Assignment, assignment));
        if (clash is null)
            return Done.Value;
        var end = clash.Assignment.EndDate?.Iso() ?? "bez końca";
        return Fail.Conflict(
            new Problem(
                "assignment.overlap",
                "#/startDate",
                $"Pracownik {assignment.EmployeeId} ma już {assignment.ProjectCode} od {clash.Assignment.StartDate.Iso()} do {end} (przypisanie {clash.Id})."
            )
        );
    }

    /// <summary>An assignment's days in a month: who, project and range clipped to the month; null = no days in that month.</summary>
    private static (int EmployeeId, string ProjectCode, DateOnly From, DateOnly To)? DaysIn(Assignment? assignment, YearMonth month)
    {
        if (assignment is null)
            return null;
        var from = assignment.StartDate > month.FirstDay ? assignment.StartDate : month.FirstDay;
        var end = assignment.EndDate ?? DateOnly.MaxValue;
        var to = end < month.LastDay ? end : month.LastDay;
        return from > to ? null : (assignment.EmployeeId, assignment.ProjectCode, from, to);
    }

    private static bool Overlaps(Assignment a, Assignment b) =>
        a.EmployeeId == b.EmployeeId
        && a.ProjectCode == b.ProjectCode
        && a.StartDate <= (b.EndDate ?? DateOnly.MaxValue)
        && b.StartDate <= (a.EndDate ?? DateOnly.MaxValue);
}
