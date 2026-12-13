using Calculations.Api.Common;
using Calculations.Api.Common.Http;
using Calculations.Api.Features.Assignments.Data;
using Calculations.Api.Persistence;
using Calculations.Domain;
using Calculations.Domain.Staff;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace Calculations.Api.Features.Assignments;

/// <summary>DELETE /api/assignments/{id} - 204; 409 assignment.closed_month when it has days in a closed month.</summary>
public static class DeleteAssignment
{
    public sealed record Command(int Id) : ICommand<Result<Done>>;

    internal static void Map(RouteGroupBuilder group) =>
        group.MapDelete(ApiEndpoints.Assignments.ById, Endpoint).WithName("Delete assignment").WithSummary("Delete an assignment");

    private static async Task<Results<NoContent, ProblemResult>> Endpoint(int id, ISender sender, CancellationToken ct) =>
        (await sender.Send(new Command(id), ct)).ToNoContent();

    public sealed class Handler(HrDbContext db, PayrollMonthStore months) : ICommandHandler<Command, Result<Done>>
    {
        public async ValueTask<Result<Done>> Handle(Command command, CancellationToken cancellationToken)
        {
            var row = await db.LockAssignmentAsync(command.Id, cancellationToken);
            if (row is null)
                return StaffProblems.AssignmentNotFound(command.Id);
            var open = await months.EnsureAssignmentMonthsOpenAsync(
                "Usunięcie przypisania",
                AssignmentWrites.ToDomain(row),
                null,
                cancellationToken
            );
            if (!open.TryGet(out _, out var closed))
                return closed;
            await db.Assignments.Where(a => a.Id == command.Id).ExecuteDeleteAsync(cancellationToken);
            return Done.Value;
        }
    }
}
