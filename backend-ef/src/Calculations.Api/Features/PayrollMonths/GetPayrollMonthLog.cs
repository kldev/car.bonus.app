using Calculations.Api.Common;
using Calculations.Api.Common.Http;
using Calculations.Api.Persistence;
using Calculations.Domain;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace Calculations.Api.Features.PayrollMonths;

/// <summary>GET /api/payroll-months/{month}/log - who calculated, closed and reopened the month, and why.</summary>
public static class GetPayrollMonthLog
{
    public sealed record Query(YearMonth Month) : IQuery<IReadOnlyList<Item>>;

    public sealed record Item(int Id, YearMonth Month, string Action, DateTime ActedAt, string ActedBy, string? Detail);

    internal static void Map(RouteGroupBuilder group) =>
        group.MapGet(ApiEndpoints.PayrollMonths.Log, Endpoint).WithName("Get payroll month log").WithSummary("History of a payroll month");

    private static async Task<Results<Ok<IReadOnlyList<Item>>, ProblemResult>> Endpoint(string month, ISender sender, CancellationToken ct)
    {
        if (!RouteValues.Month(month).TryGet(out var parsed, out var failure))
            return new ProblemResult(failure);
        return TypedResults.Ok(await sender.Send(new Query(parsed), ct));
    }

    public sealed class Handler(HrDbContext db) : IQueryHandler<Query, IReadOnlyList<Item>>
    {
        public async ValueTask<IReadOnlyList<Item>> Handle(Query query, CancellationToken cancellationToken)
        {
            var start = query.Month.FirstDay;
            var rows = await db
                .PayrollMonthLogList.AsNoTracking()
                .Where(l => l.MonthStart == start)
                .OrderBy(l => l.Id)
                .ToListAsync(cancellationToken);
            return [.. rows.Select(l => new Item(l.Id, YearMonth.From(l.MonthStart), l.ActionCode, l.ActedAt, l.ActedBy, l.Detail))];
        }
    }
}
