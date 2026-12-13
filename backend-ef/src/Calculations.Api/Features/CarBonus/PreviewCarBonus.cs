using Calculations.Api.Common;
using Calculations.Api.Common.Http;
using Calculations.Api.Features.CarBonus.Data;
using Calculations.Api.Persistence;
using Calculations.Domain;
using Calculations.Domain.CarBonus;
using Mediator;

namespace Calculations.Api.Features.CarBonus;

/// <summary>
/// GET /api/car-bonus/{month}/preview?employeeId&amp;workingDaysOnly - day by day without saving; a missing rate shows
/// as amountEur null instead of refusing, so the cause is visible before a calculation would fail.
/// </summary>
public static class PreviewCarBonus
{
    public sealed record Query(YearMonth Month, int? EmployeeId, bool WorkingDaysOnly) : IQuery<Result<IReadOnlyList<CarBonusDay>>>;

    internal static void Map(RouteGroupBuilder group) =>
        group
            .MapGet(ApiEndpoints.CarBonus.Preview, Endpoint)
            .WithName("Preview car bonus")
            .WithSummary("Day-by-day preview without saving");

    private static async Task<Results<Ok<IReadOnlyList<CarBonusDay>>, ProblemResult>> Endpoint(
        string month,
        int? employeeId,
        bool? workingDaysOnly,
        ISender sender,
        CancellationToken ct
    )
    {
        if (!RouteValues.Month(month).TryGet(out var parsed, out var failure))
            return new ProblemResult(failure);
        return (await sender.Send(new Query(parsed, employeeId, workingDaysOnly ?? true), ct)).ToOk();
    }

    public sealed class Handler(HrDbContext db) : IQueryHandler<Query, Result<IReadOnlyList<CarBonusDay>>>
    {
        public async ValueTask<Result<IReadOnlyList<CarBonusDay>>> Handle(Query query, CancellationToken cancellationToken) =>
            CarBonusCalculator.Preview(
                await db.LoadCarBonusInputAsync(query.Month, query.EmployeeId, query.WorkingDaysOnly, cancellationToken)
            );
    }
}
