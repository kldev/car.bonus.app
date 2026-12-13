using Calculations.Api.Common;
using Calculations.Api.Common.Http;
using Calculations.Api.Features.Assignments.Data;
using Calculations.Api.Persistence;
using Calculations.Domain;
using Calculations.Domain.Staff;
using Mediator;

namespace Calculations.Api.Features.Assignments;

/// <summary>GET /api/assignments/{id} - one assignment; 404 assignment.not_found.</summary>
public static class GetAssignment
{
    public sealed record Query(int Id) : IQuery<Result<AssignmentItem>>;

    internal static void Map(RouteGroupBuilder group) =>
        group.MapGet(ApiEndpoints.Assignments.ById, Endpoint).WithName("Get assignment").WithSummary("One assignment");

    private static async Task<Results<Ok<AssignmentItem>, ProblemResult>> Endpoint(int id, ISender sender, CancellationToken ct) =>
        (await sender.Send(new Query(id), ct)).ToOk();

    public sealed class Handler(HrDbContext db) : IQueryHandler<Query, Result<AssignmentItem>>
    {
        public async ValueTask<Result<AssignmentItem>> Handle(Query query, CancellationToken cancellationToken) =>
            await db.AssignmentItemAsync(query.Id, cancellationToken) is { } item ? item : StaffProblems.AssignmentNotFound(query.Id);
    }
}
