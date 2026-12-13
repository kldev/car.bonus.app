using Calculations.Api.Common;
using Calculations.Api.Common.Http;
using Calculations.Api.Persistence;
using Calculations.Domain;
using Calculations.Domain.CarBonus;
using Calculations.Domain.Staff;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace Calculations.Api.Features.CarStatus;

/// <summary>DELETE /api/employees/{employeeId}/car-status/{effectiveFrom} - removes a wrong entry; the same closed-month rule as saving.</summary>
public static class DeleteCarStatus
{
    public sealed record Command(int EmployeeId, DateOnly EffectiveFrom) : ICommand<Result<Done>>;

    internal static void Map(RouteGroupBuilder group) =>
        group.MapDelete(ApiEndpoints.CarStatus.Change, Endpoint).WithName("Delete car status").WithSummary("Delete a car status change");

    private static async Task<Results<NoContent, ProblemResult>> Endpoint(
        int employeeId,
        string effectiveFrom,
        ISender sender,
        CancellationToken ct
    )
    {
        if (!RouteValues.Date(effectiveFrom, "#/effectiveFrom").TryGet(out var from, out var invalid))
            return new ProblemResult(invalid);
        return (await sender.Send(new Command(employeeId, from), ct)).ToNoContent();
    }

    public sealed class Handler(HrDbContext db, PayrollMonthStore months) : ICommandHandler<Command, Result<Done>>
    {
        public async ValueTask<Result<Done>> Handle(Command command, CancellationToken cancellationToken)
        {
            var closed = await months.LockClosedFromAsync(command.EffectiveFrom.PayrollMonth(), cancellationToken);
            if (!CarStatusChangePolicy.EnsureMonthsOpen(command.EffectiveFrom, closed, deleting: true).TryGet(out _, out var refused))
                return refused;
            var deleted = await db
                .CarStatusChanges.Where(c => c.EmployeeId == command.EmployeeId && c.EffectiveFrom == command.EffectiveFrom)
                .ExecuteDeleteAsync(cancellationToken);
            return deleted > 0 ? Done.Value : StaffProblems.CarStatusNotFound(command.EmployeeId, command.EffectiveFrom);
        }
    }
}
