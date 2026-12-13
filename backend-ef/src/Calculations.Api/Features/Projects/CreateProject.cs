using Calculations.Api.Common;
using Calculations.Api.Common.Http;
using Calculations.Api.Features.Projects.Data;
using Calculations.Api.Persistence;
using Calculations.Api.Persistence.Entities;
using Calculations.Domain;
using Calculations.Domain.Staff;
using Mediator;

namespace Calculations.Api.Features.Projects;

/// <summary>POST /api/projects {"code","name"} - 201; the code is saved in capital letters; 409 project.exists when it is taken.</summary>
public static class CreateProject
{
    public sealed record Request(string? Code, string? Name);

    public sealed record Command(string? Code, string? Name) : ICommand<Result<ProjectItem>>;

    internal static void Map(RouteGroupBuilder group) =>
        group.MapPost(ApiEndpoints.Projects.Create, Endpoint).WithName("Create project").WithSummary("Add a project");

    private static async Task<Results<Created<ProjectItem>, ProblemResult>> Endpoint(Request? request, ISender sender, CancellationToken ct)
    {
        var result = await sender.Send(new Command(request?.Code, request?.Name), ct);
        return result.TryGet(out var item, out var failure)
            ? TypedResults.Created(ApiEndpoints.Projects.Of(item.Code), item)
            : new ProblemResult(failure);
    }

    public sealed class Handler(HrDbContext db, CurrentPerson person, TimeProvider clock) : ICommandHandler<Command, Result<ProjectItem>>
    {
        public async ValueTask<Result<ProjectItem>> Handle(Command command, CancellationToken cancellationToken)
        {
            if (!ProjectPolicy.Validate(command.Code, command.Name).TryGet(out var project, out var failure))
                return failure;
            var exists = await db.ProjectExistsAsync(project.Code, cancellationToken);
            if (!ProjectPolicy.EnsureNew(project.Code, exists).TryGet(out _, out var taken))
                return taken;
            db.Projects.Add(
                new ProjectEntity
                {
                    Code = project.Code,
                    Name = project.Name,
                    CreatedAt = clock.UtcNowToSecond(),
                    CreatedBy = person.Login,
                }
            );
            await db.SaveChangesAsync(cancellationToken);
            return (await db.ProjectItemAsync(project.Code, cancellationToken))!;
        }
    }
}
