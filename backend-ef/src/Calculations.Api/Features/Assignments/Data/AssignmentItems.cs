using Calculations.Api.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Calculations.Api.Features.Assignments.Data;

/// <summary>An assignment with the employee's and project's names (view hr.assignments_list); EndDate null = open-ended.</summary>
public sealed record AssignmentItem(
    int Id,
    int EmployeeId,
    string FullName,
    string ProjectCode,
    string ProjectName,
    DateOnly StartDate,
    DateOnly? EndDate
);

public static class AssignmentItems
{
    extension(HrDbContext db)
    {
        /// <summary>Optional filters; ordered by employee, then start - like the Quarkus API.</summary>
        public Task<List<AssignmentItem>> AssignmentItemsAsync(int? employeeId, string? projectCode, CancellationToken ct)
        {
            var rows = db.AssignmentsList.AsNoTracking();
            if (employeeId is { } employee)
                rows = rows.Where(a => a.EmployeeId == employee);
            if (projectCode is { } code)
                rows = rows.Where(a => a.ProjectCode == code);
            return rows.OrderBy(a => a.FullName)
                .ThenBy(a => a.EmployeeId)
                .ThenBy(a => a.StartDate)
                .ThenBy(a => a.Id)
                .Select(a => new AssignmentItem(a.Id, a.EmployeeId, a.FullName, a.ProjectCode, a.ProjectName, a.StartDate, a.EndDate))
                .ToListAsync(ct);
        }

        public Task<AssignmentItem?> AssignmentItemAsync(int id, CancellationToken ct) =>
            db
                .AssignmentsList.AsNoTracking()
                .Where(a => a.Id == id)
                .Select(a => new AssignmentItem(a.Id, a.EmployeeId, a.FullName, a.ProjectCode, a.ProjectName, a.StartDate, a.EndDate))
                .SingleOrDefaultAsync(ct);
    }
}
