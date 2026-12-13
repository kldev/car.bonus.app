using Calculations.Api.Common;
using Calculations.Api.Features.Assignments.Data;
using Calculations.Api.Persistence;
using Calculations.Domain.Staff;
using Mediator;

namespace Calculations.Api.Features.Assignments;

/// <summary>GET /api/assignments?employeeId=2&amp;projectCode=PRJ-B - both filters optional, the code in any case.</summary>
public static class GetAssignments
{
    public sealed record Query(int? EmployeeId, string? ProjectCode) : IQuery<IReadOnlyList<AssignmentItem>>;

    internal static void Map(RouteGroupBuilder group) =>
        group
            .MapGet(ApiEndpoints.Assignments.List, Endpoint)
            .WithName("Get assignments")
            .WithSummary("Assignments, optionally of one employee or project");

    private static async Task<Ok<IReadOnlyList<AssignmentItem>>> Endpoint(
        int? employeeId,
        string? projectCode,
        ISender sender,
        CancellationToken ct
    ) => TypedResults.Ok(await sender.Send(new Query(employeeId, projectCode), ct));

    public sealed class Handler(HrDbContext db) : IQueryHandler<Query, IReadOnlyList<AssignmentItem>>
    {
        public async ValueTask<IReadOnlyList<AssignmentItem>> Handle(Query query, CancellationToken cancellationToken)
        {
            var code = ProjectPolicy.NormalizeCode(query.ProjectCode);
            return await db.AssignmentItemsAsync(query.EmployeeId, code.Length == 0 ? null : code, cancellationToken);
        }
    }
}
