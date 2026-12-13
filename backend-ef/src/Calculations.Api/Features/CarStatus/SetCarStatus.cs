using Calculations.Api.Common;
using Calculations.Api.Common.Http;
using Calculations.Api.Persistence;
using Calculations.Api.Persistence.Entities;
using Calculations.Domain;
using Calculations.Domain.CarBonus;
using Calculations.Domain.Staff;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace Calculations.Api.Features.CarStatus;

/// <summary>
/// PUT /api/employees/{employeeId}/car-status/{effectiveFrom} {"carCode","plateNo"} - a car status change "from a day":
/// 201 a new entry, 204 a correction of the entry with the same date. 409 car_status.closed_month when it reaches a closed month -
/// checked under the locks of the months from that day on, so a month cannot be closed in between.
/// </summary>
public static class SetCarStatus
{
    /// <summary>Nullable CarCode: a missing one is a constraint violation, like @NotNull in the Quarkus API.</summary>
    public sealed record Request(CarCode? CarCode, string? PlateNo);

    public sealed record Command(int EmployeeId, DateOnly EffectiveFrom, CarCode CarCode, string? PlateNo) : ICommand<Result<bool>>;

    internal static void Map(RouteGroupBuilder group) =>
        group.MapPut(ApiEndpoints.CarStatus.Change, Endpoint).WithName("Set car status").WithSummary("Save a car status change from a day");

    private static async Task<Results<Created, NoContent, ProblemResult, ConstraintViolationResult>> Endpoint(
        int employeeId,
        string effectiveFrom,
        Request? request,
        ISender sender,
        CancellationToken ct
    )
    {
        // the body is checked before the path, as Hibernate Validator does it in the Quarkus API (method.parameter.field)
        if (request?.CarCode is not { } carCode)
            return new ConstraintViolationResult(new Violation("set.request.carCode", "must not be null"));
        if (!RouteValues.Date(effectiveFrom, "#/effectiveFrom").TryGet(out var from, out var invalid))
            return new ProblemResult(invalid);
        var result = await sender.Send(new Command(employeeId, from, carCode, request.PlateNo), ct);
        if (!result.TryGet(out var created, out var failure))
            return new ProblemResult(failure);
        return created ? TypedResults.Created(ApiEndpoints.CarStatus.ChangeOf(employeeId, from.Iso())) : TypedResults.NoContent();
    }

    public sealed class Handler(HrDbContext db, PayrollMonthStore months, CurrentPerson person, TimeProvider clock)
        : ICommandHandler<Command, Result<bool>>
    {
        public async ValueTask<Result<bool>> Handle(Command command, CancellationToken cancellationToken)
        {
            if (
                !CarStatusChangePolicy
                    .Validate(command.EmployeeId, command.EffectiveFrom, command.CarCode, command.PlateNo)
                    .TryGet(out var change, out var failure)
            )
                return failure;
            if (!await db.EmployeeExistsAsync(change.EmployeeId, cancellationToken))
                return StaffProblems.EmployeeNotFound(change.EmployeeId);
            var closed = await months.LockClosedFromAsync(change.EffectiveFrom.PayrollMonth(), cancellationToken);
            if (!CarStatusChangePolicy.EnsureMonthsOpen(change.EffectiveFrom, closed).TryGet(out _, out var refused))
                return refused;

            var now = clock.UtcNowToSecond();
            var existing = await db
                .CarStatusChanges.FromSql(
                    $"SELECT employee_id, effective_from, car_code, plate_no, recorded_at, recorded_by FROM hr.car_status_changes WITH (UPDLOCK, HOLDLOCK, ROWLOCK) WHERE employee_id = {change.EmployeeId} AND effective_from = {change.EffectiveFrom}"
                )
                .SingleOrDefaultAsync(cancellationToken);
            if (existing is not null)
            {
                existing.CarCode = change.CarCode;
                existing.PlateNo = change.PlateNo;
                existing.RecordedAt = now;
                existing.RecordedBy = person.Login;
                return false;
            }
            db.CarStatusChanges.Add(
                new CarStatusChangeEntity
                {
                    EmployeeId = change.EmployeeId,
                    EffectiveFrom = change.EffectiveFrom,
                    CarCode = change.CarCode,
                    PlateNo = change.PlateNo,
                    RecordedAt = now,
                    RecordedBy = person.Login,
                }
            );
            return true;
        }
    }
}
