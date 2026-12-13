using Calculations.Api.Common;
using Calculations.Api.Common.Http;
using Calculations.Api.Persistence;
using Calculations.Domain;
using Calculations.Domain.Staff;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace Calculations.Api.Features.Employees;

/// <summary>DELETE /api/employees/{id} - 204; 409 employee.in_use when the employee has assignments, car statuses or results.</summary>
public static class DeleteEmployee
{
    public sealed record Command(int Id) : ICommand<Result<Done>>;

    internal static void Map(RouteGroupBuilder group) =>
        group
            .MapDelete(ApiEndpoints.Employees.ById, Endpoint)
            .WithName("Delete employee")
            .WithSummary("Delete an employee with no history");

    private static async Task<Results<NoContent, ProblemResult>> Endpoint(int id, ISender sender, CancellationToken ct) =>
        (await sender.Send(new Command(id), ct)).ToNoContent();

    public sealed class Handler(HrDbContext db) : ICommandHandler<Command, Result<Done>>
    {
        public async ValueTask<Result<Done>> Handle(Command command, CancellationToken cancellationToken)
        {
            var id = command.Id;
            if (!await db.EmployeeExistsAsync(id, cancellationToken))
                return StaffProblems.EmployeeNotFound(id);
            var used =
                await db.Assignments.AnyAsync(a => a.EmployeeId == id, cancellationToken)
                || await db.CarStatusChanges.AnyAsync(c => c.EmployeeId == id, cancellationToken)
                || await db.CarBonusMonths.AnyAsync(m => m.EmployeeId == id, cancellationToken);
            if (!EmployeePolicy.EnsureDeletable(id, used).TryGet(out _, out var failure))
                return failure;
            await db.Employees.Where(e => e.Id == id).ExecuteDeleteAsync(cancellationToken);
            return Done.Value;
        }
    }
}
