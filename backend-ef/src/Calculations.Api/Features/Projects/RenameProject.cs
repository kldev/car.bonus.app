using Calculations.Api.Common;
using Calculations.Api.Common.Http;
using Calculations.Api.Features.Projects.Data;
using Calculations.Api.Persistence;
using Calculations.Domain;
using Calculations.Domain.Staff;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace Calculations.Api.Features.Projects;

/// <summary>PUT /api/projects/{code} {"name"} - only the name changes, the code is the key; 400 before 404.</summary>
public static class RenameProject
{
    public sealed record Request(string? Name);

    public sealed record Command(string Code, string? Name) : ICommand<Result<ProjectItem>>;

    internal static void Map(RouteGroupBuilder group) =>
        group.MapPut(ApiEndpoints.Projects.ByCode, Endpoint).WithName("Rename project").WithSummary("Change a project's name");

    private static async Task<Results<Ok<ProjectItem>, ProblemResult>> Endpoint(
        string code,
        Request? request,
        ISender sender,
        CancellationToken ct
    ) => (await sender.Send(new Command(code, request?.Name), ct)).ToOk();

    public sealed class Handler(HrDbContext db) : ICommandHandler<Command, Result<ProjectItem>>
    {
        public async ValueTask<Result<ProjectItem>> Handle(Command command, CancellationToken cancellationToken)
        {
            if (!ProjectPolicy.ValidateName(command.Name).TryGet(out var name, out var failure))
                return failure;
            var code = ProjectPolicy.NormalizeCode(command.Code);
            var project = await db.Projects.SingleOrDefaultAsync(p => p.Code == code, cancellationToken);
            if (project is null)
                return StaffProblems.ProjectNotFound(code);
            project.Name = name;
            await db.SaveChangesAsync(cancellationToken);
            return (await db.ProjectItemAsync(code, cancellationToken))!;
        }
    }
}
