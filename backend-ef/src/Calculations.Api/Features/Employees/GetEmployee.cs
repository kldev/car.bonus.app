using Calculations.Api.Common;
using Calculations.Api.Common.Http;
using Calculations.Api.Features.Employees.Data;
using Calculations.Api.Persistence;
using Calculations.Domain;
using Calculations.Domain.Staff;
using Mediator;

namespace Calculations.Api.Features.Employees;

/// <summary>GET /api/employees/{id} - one employee; 404 employee.not_found.</summary>
public static class GetEmployee
{
    public sealed record Query(int Id) : IQuery<Result<EmployeeItem>>;

    internal static void Map(RouteGroupBuilder group) =>
        group.MapGet(ApiEndpoints.Employees.ById, Endpoint).WithName("Get employee").WithSummary("One employee");

    private static async Task<Results<Ok<EmployeeItem>, ProblemResult>> Endpoint(int id, ISender sender, CancellationToken ct) =>
        (await sender.Send(new Query(id), ct)).ToOk();

    public sealed class Handler(HrDbContext db) : IQueryHandler<Query, Result<EmployeeItem>>
    {
        public async ValueTask<Result<EmployeeItem>> Handle(Query query, CancellationToken cancellationToken) =>
            await db.EmployeeItemAsync(query.Id, cancellationToken) is { } item ? item : StaffProblems.EmployeeNotFound(query.Id);
    }
}
