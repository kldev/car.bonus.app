using Calculations.Api.Common;
using Calculations.Api.Persistence;
using Calculations.Domain.CarBonus;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace Calculations.Api.Features.CarStatus;

/// <summary>GET /api/employees/{employeeId}/car-status - periods worked out from the changes (view hr.car_status_periods).</summary>
public static class GetCarStatusPeriods
{
    public sealed record Query(int EmployeeId) : IQuery<IReadOnlyList<Item>>;

    /// <summary>Dates inclusive; ValidTo null = until further notice.</summary>
    public sealed record Item(CarCode CarCode, string? PlateNo, DateOnly ValidFrom, DateOnly? ValidTo);

    internal static void Map(RouteGroupBuilder group) =>
        group
            .MapGet(ApiEndpoints.CarStatus.Periods, Endpoint)
            .WithName("Get car status periods")
            .WithSummary("Car status periods of an employee");

    private static async Task<Ok<IReadOnlyList<Item>>> Endpoint(int employeeId, ISender sender, CancellationToken ct) =>
        TypedResults.Ok(await sender.Send(new Query(employeeId), ct));

    public sealed class Handler(HrDbContext db) : IQueryHandler<Query, IReadOnlyList<Item>>
    {
        public async ValueTask<IReadOnlyList<Item>> Handle(Query query, CancellationToken cancellationToken) =>
            await db
                .CarStatusPeriods.AsNoTracking()
                .Where(p => p.EmployeeId == query.EmployeeId)
                .OrderBy(p => p.ValidFrom)
                .Select(p => new Item(p.CarCode, p.PlateNo, p.ValidFrom, p.ValidTo))
                .ToListAsync(cancellationToken);
    }
}
