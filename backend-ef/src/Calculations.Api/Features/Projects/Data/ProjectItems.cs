using Calculations.Api.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Calculations.Api.Features.Projects.Data;

/// <summary>A project with the number of people on it, all and active today (view hr.projects_list).</summary>
public sealed record ProjectItem(
    string Code,
    string Name,
    int EmployeeCount,
    int ActiveEmployeeCount,
    DateTime CreatedAt,
    string CreatedBy
);

public static class ProjectItems
{
    extension(HrDbContext db)
    {
        public Task<List<ProjectItem>> ProjectItemsAsync(CancellationToken ct) =>
            db
                .ProjectsList.AsNoTracking()
                .OrderBy(p => p.Code)
                .Select(p => new ProjectItem(p.Code, p.Name, p.EmployeeCount, p.ActiveEmployeeCount, p.CreatedAt, p.CreatedBy))
                .ToListAsync(ct);

        public Task<ProjectItem?> ProjectItemAsync(string code, CancellationToken ct) =>
            db
                .ProjectsList.AsNoTracking()
                .Where(p => p.Code == code)
                .Select(p => new ProjectItem(p.Code, p.Name, p.EmployeeCount, p.ActiveEmployeeCount, p.CreatedAt, p.CreatedBy))
                .SingleOrDefaultAsync(ct);
    }
}
