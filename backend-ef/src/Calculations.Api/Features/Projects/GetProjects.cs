using Calculations.Api.Common;
using Calculations.Api.Features.Projects.Data;
using Calculations.Api.Persistence;
using Mediator;

namespace Calculations.Api.Features.Projects;

/// <summary>GET /api/projects - projects by code, with the number of people on them.</summary>
public static class GetProjects
{
    public sealed record Query : IQuery<IReadOnlyList<ProjectItem>>;

    internal static void Map(RouteGroupBuilder group) =>
        group.MapGet(ApiEndpoints.Projects.List, Endpoint).WithName("Get projects").WithSummary("Projects with their people counts");

    private static async Task<Ok<IReadOnlyList<ProjectItem>>> Endpoint(ISender sender, CancellationToken ct) =>
        TypedResults.Ok(await sender.Send(new Query(), ct));

    public sealed class Handler(HrDbContext db) : IQueryHandler<Query, IReadOnlyList<ProjectItem>>
    {
        public async ValueTask<IReadOnlyList<ProjectItem>> Handle(Query query, CancellationToken cancellationToken) =>
            await db.ProjectItemsAsync(cancellationToken);
    }
}
