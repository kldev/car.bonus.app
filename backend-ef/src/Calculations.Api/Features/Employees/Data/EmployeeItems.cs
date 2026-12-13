using Calculations.Api.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Calculations.Api.Features.Employees.Data;

/// <summary>An employee with the number of assignments (view hr.employees_list).</summary>
public sealed record EmployeeItem(int Id, string FullName, int AssignmentCount, int ActiveAssignmentCount);

public static class EmployeeItems
{
    extension(HrDbContext db)
    {
        /// <summary>Ordered by name, then id - like the Quarkus API.</summary>
        public Task<List<EmployeeItem>> EmployeeItemsAsync(CancellationToken ct) =>
            db
                .EmployeesList.AsNoTracking()
                .OrderBy(e => e.FullName)
                .ThenBy(e => e.Id)
                .Select(e => new EmployeeItem(e.Id, e.FullName, e.AssignmentCount, e.ActiveAssignmentCount))
                .ToListAsync(ct);

        public Task<EmployeeItem?> EmployeeItemAsync(int employeeId, CancellationToken ct) =>
            db
                .EmployeesList.AsNoTracking()
                .Where(e => e.Id == employeeId)
                .Select(e => new EmployeeItem(e.Id, e.FullName, e.AssignmentCount, e.ActiveAssignmentCount))
                .SingleOrDefaultAsync(ct);
    }
}
