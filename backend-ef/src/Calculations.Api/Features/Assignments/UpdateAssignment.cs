using Calculations.Api.Common;
using Calculations.Api.Common.Http;
using Calculations.Api.Features.Assignments.Data;
using Calculations.Api.Persistence;
using Calculations.Domain;
using Calculations.Domain.Staff;
using Mediator;

namespace Calculations.Api.Features.Assignments;

/// <summary>
/// PUT /api/assignments/{id} - the changed assignment. Ending an open-ended assignment after a closed month is allowed;
/// taking days from it or moving them to another employee or project is 409 assignment.closed_month.
/// </summary>
public static class UpdateAssignment
{
    public sealed record Command(int Id, AssignmentFields Fields) : ICommand<Result<AssignmentItem>>;

    internal static void Map(RouteGroupBuilder group) =>
        group.MapPut(ApiEndpoints.Assignments.ById, Endpoint).WithName("Update assignment").WithSummary("Change an assignment");

    private static async Task<Results<Ok<AssignmentItem>, ProblemResult>> Endpoint(
        int id,
        AssignmentRequest? request,
        ISender sender,
        CancellationToken ct
    )
    {
        if (!(request ?? AssignmentRequest.Empty).ToFields().TryGet(out var fields, out var invalid))
            return new ProblemResult(invalid);
        return (await sender.Send(new Command(id, fields), ct)).ToOk();
    }

    public sealed class Handler(HrDbContext db, PayrollMonthStore months) : ICommandHandler<Command, Result<AssignmentItem>>
    {
        public async ValueTask<Result<AssignmentItem>> Handle(Command command, CancellationToken cancellationToken)
        {
            var row = await db.LockAssignmentAsync(command.Id, cancellationToken);
            if (row is null)
                return StaffProblems.AssignmentNotFound(command.Id);
            if (!(await db.ValidAssignmentAsync(command.Fields, cancellationToken)).TryGet(out var assignment, out var failure))
                return failure;
            var others = (await db.AssignmentsOfAsync(assignment.EmployeeId, assignment.ProjectCode, cancellationToken)).Where(o =>
                o.Id != command.Id
            );
            if (!AssignmentPolicy.EnsureNoOverlap(assignment, others).TryGet(out _, out var overlap))
                return overlap;
            var before = AssignmentWrites.ToDomain(row);
            var open = await months.EnsureAssignmentMonthsOpenAsync("Zmiana przypisania", before, assignment, cancellationToken);
            if (!open.TryGet(out _, out var closed))
                return closed;

            row.EmployeeId = assignment.EmployeeId;
            row.ProjectCode = assignment.ProjectCode;
            row.StartDate = assignment.StartDate;
            row.EndDate = assignment.EndDate;
            await db.SaveChangesAsync(cancellationToken);
            return (await db.AssignmentItemAsync(command.Id, cancellationToken))!;
        }
    }
}
