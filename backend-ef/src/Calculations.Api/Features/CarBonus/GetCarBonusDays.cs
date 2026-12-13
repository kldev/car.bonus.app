using Calculations.Api.Common.Http;
using Calculations.Api.Persistence;
using Calculations.Domain;
using Calculations.Domain.CarBonus;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace Calculations.Api.Features.CarBonus;

/// <summary>GET /api/car-bonus/{month}/employees/{employeeId}/days - the saved days of a result: "why this amount" without recalculating.</summary>
public static class GetCarBonusDays
{
    public sealed record Query(YearMonth Month, int EmployeeId) : IQuery<IReadOnlyList<Day>>;

    public sealed record Day(DateOnly Date, bool WorkingDay, string? HolidayName, CarCode CarCode, decimal AmountEur);

    internal static void Map(RouteGroupBuilder group) =>
        group
            .MapGet("/employees/{employeeId:int}/days", Endpoint)
            .WithName("Get car bonus days")
            .WithSummary("Saved days of an employee's result");

    private static async Task<Results<Ok<IReadOnlyList<Day>>, ProblemResult>> Endpoint(
        string month,
        int employeeId,
        ISender sender,
        CancellationToken ct
    )
    {
        if (!RouteValues.Month(month).TryGet(out var parsed, out var failure))
            return new ProblemResult(failure);
        return TypedResults.Ok(await sender.Send(new Query(parsed, employeeId), ct));
    }

    public sealed class Handler(HrDbContext db) : IQueryHandler<Query, IReadOnlyList<Day>>
    {
        public async ValueTask<IReadOnlyList<Day>> Handle(Query query, CancellationToken cancellationToken)
        {
            var start = query.Month.FirstDay;
            return await db
                .CarBonusDayList.AsNoTracking()
                .Where(d => d.MonthStart == start && d.EmployeeId == query.EmployeeId)
                .OrderBy(d => d.DayDate)
                .Select(d => new Day(d.DayDate, d.IsWorkingDay, d.HolidayName, d.CarCode, d.AmountEur))
                .ToListAsync(cancellationToken);
        }
    }
}
