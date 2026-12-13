using Calculations.Api.Common;
using Calculations.Api.Common.Http;
using Calculations.Api.Persistence;
using Calculations.Domain;
using Calculations.Domain.Staff;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace Calculations.Api.Features.Projects;

/// <summary>DELETE /api/projects/{code} - 204; 409 project.in_use when the project has assignments.</summary>
public static class DeleteProject
{
    public sealed record Command(string Code) : ICommand<Result<Done>>;

    internal static void Map(RouteGroupBuilder group) =>
        group
            .MapDelete(ApiEndpoints.Projects.ByCode, Endpoint)
            .WithName("Delete project")
            .WithSummary("Delete a project with no assignments");

    private static async Task<Results<NoContent, ProblemResult>> Endpoint(string code, ISender sender, CancellationToken ct) =>
        (await sender.Send(new Command(code), ct)).ToNoContent();

    public sealed class Handler(HrDbContext db) : ICommandHandler<Command, Result<Done>>
    {
        public async ValueTask<Result<Done>> Handle(Command command, CancellationToken cancellationToken)
        {
            var code = ProjectPolicy.NormalizeCode(command.Code);
            if (!await db.ProjectExistsAsync(code, cancellationToken))
                return StaffProblems.ProjectNotFound(code);
            var used = await db.Assignments.AnyAsync(a => a.ProjectCode == code, cancellationToken);
            if (!ProjectPolicy.EnsureDeletable(code, used).TryGet(out _, out var failure))
                return failure;
            await db.Projects.Where(p => p.Code == code).ExecuteDeleteAsync(cancellationToken);
            return Done.Value;
        }
    }
}
