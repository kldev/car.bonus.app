using Calculations.Api.Common.Http;
using Calculations.Api.Persistence;
using Calculations.Api.Persistence.Entities;
using Calculations.Domain;
using Calculations.Domain.CarBonus;
using Calculations.Domain.Staff;
using Microsoft.EntityFrameworkCore;

namespace Calculations.Api.Features.Assignments.Data;

/// <summary>
/// The body of creating and changing an assignment. Dates as text "2026-11-16": a wrong format gives 400 date.invalid
/// with the field's pointer, not a JSON error; an empty text = no date.
/// </summary>
public sealed record AssignmentRequest(int? EmployeeId, string? ProjectCode, string? StartDate, string? EndDate)
{
    public static readonly AssignmentRequest Empty = new(null, null, null, null);

    public Result<AssignmentFields> ToFields()
    {
        if (!OptionalDate(StartDate, "#/startDate").TryGet(out var start, out var failure))
            return failure;
        if (!OptionalDate(EndDate, "#/endDate").TryGet(out var end, out failure))
            return failure;
        return new AssignmentFields(EmployeeId, ProjectCode, start.Value, end.Value);
    }

    private static Result<Optional> OptionalDate(string? text, string field) =>
        string.IsNullOrWhiteSpace(text) ? new Optional(null) : RouteValues.Date(text, field).Map(date => new Optional(date));

    /// <summary>Result needs a non-null value: a date or its absence.</summary>
    private sealed record Optional(DateOnly? Value);
}

/// <summary>What the client sent, not validated yet.</summary>
public sealed record AssignmentFields(int? EmployeeId, string? ProjectCode, DateOnly? StartDate, DateOnly? EndDate);

/// <summary>Rules shared by creating, changing and deleting an assignment - each under the payroll month locks.</summary>
public static class AssignmentWrites
{
    extension(HrDbContext db)
    {
        /// <summary>Data problems (400), then a missing employee or project (404).</summary>
        public async Task<Result<Assignment>> ValidAssignmentAsync(AssignmentFields fields, CancellationToken ct)
        {
            if (
                !AssignmentPolicy
                    .Validate(fields.EmployeeId, fields.ProjectCode, fields.StartDate, fields.EndDate)
                    .TryGet(out var assignment, out var failure)
            )
                return failure;
            if (!await db.EmployeeExistsAsync(assignment.EmployeeId, ct))
                return StaffProblems.EmployeeNotFound(assignment.EmployeeId);
            if (!await db.ProjectExistsAsync(assignment.ProjectCode, ct))
                return StaffProblems.ProjectNotFound(assignment.ProjectCode, "#/projectCode");
            return assignment;
        }

        /// <summary>The row locked to the end of the transaction (Hibernate's PESSIMISTIC_WRITE in the Quarkus backend).</summary>
        public Task<AssignmentEntity?> LockAssignmentAsync(int id, CancellationToken ct) =>
            db
                .Assignments.FromSql(
                    $"SELECT id, employee_id, project_code, start_date, end_date FROM hr.assignments WITH (UPDLOCK, HOLDLOCK, ROWLOCK) WHERE id = {id}"
                )
                .SingleOrDefaultAsync(ct);

        /// <summary>The same employee's periods on the same project - they may not overlap.</summary>
        public async Task<List<StoredAssignment>> AssignmentsOfAsync(int employeeId, string projectCode, CancellationToken ct)
        {
            var rows = await db
                .Assignments.AsNoTracking()
                .Where(a => a.EmployeeId == employeeId && a.ProjectCode == projectCode)
                .OrderBy(a => a.StartDate)
                .ToListAsync(ct);
            return [.. rows.Select(a => new StoredAssignment(a.Id, ToDomain(a)))];
        }
    }

    extension(PayrollMonthStore months)
    {
        /// <summary>A change may neither take nor add days in a closed month; <paramref name="action"/> goes into the message.</summary>
        public async Task<Result<Done>> EnsureAssignmentMonthsOpenAsync(
            string action,
            Assignment? before,
            Assignment? after,
            CancellationToken ct
        )
        {
            var closed = await months.LockClosedFromAsync(AssignmentPolicy.FirstMonth(before, after), ct);
            return AssignmentPolicy.EnsureMonthsOpen(closed, action, before, after);
        }
    }

    public static Assignment ToDomain(AssignmentEntity entity) =>
        new(entity.EmployeeId, entity.ProjectCode, entity.StartDate, entity.EndDate);
}
