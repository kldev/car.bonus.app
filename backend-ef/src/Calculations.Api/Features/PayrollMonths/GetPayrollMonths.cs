using Calculations.Api.Common;
using Calculations.Api.Persistence;
using Calculations.Domain;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace Calculations.Api.Features.PayrollMonths;

/// <summary>GET /api/payroll-months - every calculated month, newest first, with its state and total.</summary>
public static class GetPayrollMonths
{
    public sealed record Query : IQuery<IReadOnlyList<Item>>;

    public sealed record Item(YearMonth Month, bool Closed, DateTime? ClosedAt, string? ClosedBy, long EmployeeCount, decimal TotalEur);

    internal static void Map(RouteGroupBuilder group) =>
        group
            .MapGet(ApiEndpoints.PayrollMonths.List, Endpoint)
            .WithName("Get payroll months")
            .WithSummary("Payroll months with state and total");

    private static async Task<Ok<IReadOnlyList<Item>>> Endpoint(ISender sender, CancellationToken ct) =>
        TypedResults.Ok(await sender.Send(new Query(), ct));

    public sealed class Handler(HrDbContext db) : IQueryHandler<Query, IReadOnlyList<Item>>
    {
        public async ValueTask<IReadOnlyList<Item>> Handle(Query query, CancellationToken cancellationToken)
        {
            var rows = await db.PayrollMonthList.AsNoTracking().OrderByDescending(m => m.MonthStart).ToListAsync(cancellationToken);
            return
            [
                .. rows.Select(m => new Item(
                    YearMonth.From(m.MonthStart),
                    m.IsClosed,
                    m.ClosedAt,
                    m.ClosedBy,
                    m.EmployeeCount,
                    m.TotalEur
                )),
            ];
        }
    }
}
