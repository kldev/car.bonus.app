using System.Globalization;
using Calculations.Api.Common;
using Calculations.Api.Common.Http;
using Calculations.Api.Persistence;
using Calculations.Domain;
using Calculations.Domain.Payroll;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace Calculations.Api.Features.PayrollMonths;

/// <summary>
/// POST /api/payroll-months/{month}/close - after payout: 204; a month never calculated or already closed = 409.
/// Takes the month lock, so it waits for a running calculation.
/// </summary>
public static class ClosePayrollMonth
{
    public sealed record Command(YearMonth Month) : ICommand<Result<Done>>;

    internal static void Map(RouteGroupBuilder group) =>
        group.MapPost(ApiEndpoints.PayrollMonths.Close, Endpoint).WithName("Close payroll month").WithSummary("Close a month after payout");

    private static async Task<Results<NoContent, ProblemResult>> Endpoint(string month, ISender sender, CancellationToken ct)
    {
        if (!RouteValues.Month(month).TryGet(out var parsed, out var failure))
            return new ProblemResult(failure);
        return (await sender.Send(new Command(parsed), ct)).ToNoContent();
    }

    public sealed class Handler(HrDbContext db, PayrollMonthStore months, CurrentPerson person, TimeProvider clock)
        : ICommandHandler<Command, Result<Done>>
    {
        public async ValueTask<Result<Done>> Handle(Command command, CancellationToken cancellationToken)
        {
            var row = await months.LockAsync(command.Month, cancellationToken);
            if (
                !PayrollMonth
                    .RequireCalculated(command.Month, row is null ? null : PayrollMonthStore.ToDomain(row))
                    .TryGet(out var month, out var failure)
            )
                return failure;
            if (!month.Close(person.Login, new DateTimeOffset(clock.UtcNowToSecond(), TimeSpan.Zero)).TryGet(out _, out var closed))
                return closed;
            PayrollMonthStore.Apply(month, row!);

            var start = command.Month.FirstDay;
            var employees = await db.CarBonusMonths.CountAsync(m => m.MonthStart == start, cancellationToken);
            var total = await db.CarBonusMonths.Where(m => m.MonthStart == start).SumAsync(m => m.TotalEur, cancellationToken);
            months.Log(
                command.Month,
                PayrollMonthActions.Closed,
                $"pracowników: {employees}, suma EUR: {total.ToString("0.00", CultureInfo.InvariantCulture)}"
            );
            return Done.Value;
        }
    }
}
