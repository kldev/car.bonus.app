using Calculations.Api.Common;
using Calculations.Api.Features.Employees.Data;
using Calculations.Api.Persistence;
using Mediator;

namespace Calculations.Api.Features.Employees;

/// <summary>GET /api/employees - employees with the number of assignments, all and active today.</summary>
public static class GetEmployees
{
    public sealed record Query : IQuery<IReadOnlyList<EmployeeItem>>;

    internal static void Map(RouteGroupBuilder group) =>
        group.MapGet(ApiEndpoints.Employees.List, Endpoint).WithName("Get employees").WithSummary("Employees with their assignment counts");

    private static async Task<Ok<IReadOnlyList<EmployeeItem>>> Endpoint(ISender sender, CancellationToken ct) =>
        TypedResults.Ok(await sender.Send(new Query(), ct));

    public sealed class Handler(HrDbContext db) : IQueryHandler<Query, IReadOnlyList<EmployeeItem>>
    {
        public async ValueTask<IReadOnlyList<EmployeeItem>> Handle(Query query, CancellationToken cancellationToken) =>
            await db.EmployeeItemsAsync(cancellationToken);
    }
}
