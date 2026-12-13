using Calculations.Api.Common;
using Calculations.Api.Common.Http;
using Calculations.Api.Features.Assignments.Data;
using Calculations.Api.Persistence;
using Calculations.Api.Persistence.Entities;
using Calculations.Domain;
using Calculations.Domain.Staff;
using Mediator;

namespace Calculations.Api.Features.Assignments;

/// <summary>
/// POST /api/assignments - 201 with the new assignment. 409 assignment.overlap when the same employee already has
/// an overlapping period on the project, 409 assignment.closed_month when it adds days to a closed month.
/// </summary>
public static class CreateAssignment
{
    public sealed record Command(AssignmentFields Fields) : ICommand<Result<AssignmentItem>>;

    internal static void Map(RouteGroupBuilder group) =>
        group
            .MapPost(ApiEndpoints.Assignments.Create, Endpoint)
            .WithName("Create assignment")
            .WithSummary("Assign an employee to a project");

    private static async Task<Results<Created<AssignmentItem>, ProblemResult>> Endpoint(
        AssignmentRequest? request,
        ISender sender,
        CancellationToken ct
    )
    {
        if (!(request ?? AssignmentRequest.Empty).ToFields().TryGet(out var fields, out var invalid))
            return new ProblemResult(invalid);
        var result = await sender.Send(new Command(fields), ct);
        return result.TryGet(out var item, out var failure)
            ? TypedResults.Created(ApiEndpoints.Assignments.Of(item.Id), item)
            : new ProblemResult(failure);
    }

    public sealed class Handler(HrDbContext db, PayrollMonthStore months) : ICommandHandler<Command, Result<AssignmentItem>>
    {
        public async ValueTask<Result<AssignmentItem>> Handle(Command command, CancellationToken cancellationToken)
        {
            if (!(await db.ValidAssignmentAsync(command.Fields, cancellationToken)).TryGet(out var assignment, out var failure))
                return failure;
            var others = await db.AssignmentsOfAsync(assignment.EmployeeId, assignment.ProjectCode, cancellationToken);
            if (!AssignmentPolicy.EnsureNoOverlap(assignment, others).TryGet(out _, out var overlap))
                return overlap;
            var open = await months.EnsureAssignmentMonthsOpenAsync("Przypisanie", null, assignment, cancellationToken);
            if (!open.TryGet(out _, out var closed))
                return closed;

            var entity = new AssignmentEntity
            {
                EmployeeId = assignment.EmployeeId,
                ProjectCode = assignment.ProjectCode,
                StartDate = assignment.StartDate,
                EndDate = assignment.EndDate,
            };
            db.Assignments.Add(entity);
            await db.SaveChangesAsync(cancellationToken); // IDENTITY: the database gives the id on INSERT
            return (await db.AssignmentItemAsync(entity.Id, cancellationToken))!;
        }
    }
}
