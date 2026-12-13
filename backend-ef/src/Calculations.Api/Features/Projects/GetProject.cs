using Calculations.Api.Common;
using Calculations.Api.Common.Http;
using Calculations.Api.Features.Projects.Data;
using Calculations.Api.Persistence;
using Calculations.Domain;
using Calculations.Domain.Staff;
using Mediator;

namespace Calculations.Api.Features.Projects;

/// <summary>GET /api/projects/{code} - one project; the code in any case (prj-a = PRJ-A); 404 project.not_found.</summary>
public static class GetProject
{
    public sealed record Query(string Code) : IQuery<Result<ProjectItem>>;

    internal static void Map(RouteGroupBuilder group) =>
        group.MapGet(ApiEndpoints.Projects.ByCode, Endpoint).WithName("Get project").WithSummary("One project");

    private static async Task<Results<Ok<ProjectItem>, ProblemResult>> Endpoint(string code, ISender sender, CancellationToken ct) =>
        (await sender.Send(new Query(code), ct)).ToOk();

    public sealed class Handler(HrDbContext db) : IQueryHandler<Query, Result<ProjectItem>>
    {
        public async ValueTask<Result<ProjectItem>> Handle(Query query, CancellationToken cancellationToken)
        {
            var code = ProjectPolicy.NormalizeCode(query.Code);
            return await db.ProjectItemAsync(code, cancellationToken) is { } item ? item : StaffProblems.ProjectNotFound(code);
        }
    }
}
