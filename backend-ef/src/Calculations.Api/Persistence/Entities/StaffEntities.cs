namespace Calculations.Api.Persistence.Entities;

/// <summary>hr.employees</summary>
public sealed class EmployeeEntity
{
    public int Id { get; init; }
    public required string FullName { get; set; }
}

/// <summary>hr.projects - the code is picked by a person (PRJ-A), not generated.</summary>
public sealed class ProjectEntity
{
    public required string Code { get; init; }
    public required string Name { get; set; }
    public DateTime CreatedAt { get; init; }
    public required string CreatedBy { get; init; }
}

/// <summary>hr.assignments - dates inclusive, EndDate null = open-ended.</summary>
public sealed class AssignmentEntity
{
    public int Id { get; init; }
    public int EmployeeId { get; set; }
    public required string ProjectCode { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
}
