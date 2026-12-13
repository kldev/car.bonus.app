using Calculations.Api.Common.Endpoints;

namespace Calculations.Api.Features.Assignments;

/// <summary>/api/assignments - employees on projects, dates inclusive, endDate null = open-ended.</summary>
internal sealed class AssignmentsEndpoints : IEndpointGroup
{
    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("").WithTags("Assignments");
        GetAssignments.Map(group);
        GetAssignment.Map(group);
        CreateAssignment.Map(group);
        UpdateAssignment.Map(group);
        DeleteAssignment.Map(group);
    }
}
