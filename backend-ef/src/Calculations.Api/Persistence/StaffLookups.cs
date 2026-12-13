using Microsoft.EntityFrameworkCore;

namespace Calculations.Api.Persistence;

/// <summary>Existence checks shared by the employee, project, assignment and car status slices.</summary>
public static class StaffLookups
{
    extension(HrDbContext db)
    {
        public Task<bool> EmployeeExistsAsync(int employeeId, CancellationToken ct) => db.Employees.AnyAsync(e => e.Id == employeeId, ct);

        public Task<bool> ProjectExistsAsync(string code, CancellationToken ct) => db.Projects.AnyAsync(p => p.Code == code, ct);
    }
}
