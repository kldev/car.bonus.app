using Calculations.Api.Common;
using Calculations.Api.Common.Http;
using Calculations.Api.Features.CarBonus.Data;
using Calculations.Api.Persistence;
using Calculations.Domain;
using Mediator;

namespace Calculations.Api.Features.CarBonus;

/// <summary>GET /api/car-bonus/{month}?employeeId - the saved result of a month (view hr.car_bonus_month_list).</summary>
public static class GetCarBonusMonth
{
    public sealed record Query(YearMonth Month, int? EmployeeId) : IQuery<IReadOnlyList<CarBonusMonthItem>>;

    internal static void Map(RouteGroupBuilder group) =>
        group.MapGet(ApiEndpoints.CarBonus.Month, Endpoint).WithName("Get car bonus month").WithSummary("Saved result of a month");

    private static async Task<Results<Ok<IReadOnlyList<CarBonusMonthItem>>, ProblemResult>> Endpoint(
        string month,
        int? employeeId,
        ISender sender,
        CancellationToken ct
    )
    {
        if (!RouteValues.Month(month).TryGet(out var parsed, out var failure))
            return new ProblemResult(failure);
        return TypedResults.Ok(await sender.Send(new Query(parsed, employeeId), ct));
    }

    public sealed class Handler(HrDbContext db) : IQueryHandler<Query, IReadOnlyList<CarBonusMonthItem>>
    {
        public async ValueTask<IReadOnlyList<CarBonusMonthItem>> Handle(Query query, CancellationToken cancellationToken) =>
            await db.SavedMonthAsync(query.Month, query.EmployeeId, cancellationToken);
    }
}
