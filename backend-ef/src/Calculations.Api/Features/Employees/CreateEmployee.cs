using Calculations.Api.Common;
using Calculations.Api.Common.Http;
using Calculations.Api.Features.Employees.Data;
using Calculations.Api.Persistence;
using Calculations.Api.Persistence.Entities;
using Calculations.Domain;
using Calculations.Domain.Staff;
using Mediator;

namespace Calculations.Api.Features.Employees;

/// <summary>POST /api/employees {"fullName"} - 201 with the new employee and a Location header; a missing name = 400.</summary>
public static class CreateEmployee
{
    /// <summary>Nullable: a missing name is a domain problem with a code (400), not a JSON error.</summary>
    public sealed record Request(string? FullName);

    public sealed record Command(string? FullName) : ICommand<Result<EmployeeItem>>;

    internal static void Map(RouteGroupBuilder group) =>
        group.MapPost(ApiEndpoints.Employees.Create, Endpoint).WithName("Create employee").WithSummary("Add an employee");

    private static async Task<Results<Created<EmployeeItem>, ProblemResult>> Endpoint(
        Request? request,
        ISender sender,
        CancellationToken ct
    )
    {
        var result = await sender.Send(new Command(request?.FullName), ct);
        return result.TryGet(out var item, out var failure)
            ? TypedResults.Created(ApiEndpoints.Employees.Of(item.Id), item)
            : new ProblemResult(failure);
    }

    public sealed class Handler(HrDbContext db) : ICommandHandler<Command, Result<EmployeeItem>>
    {
        public async ValueTask<Result<EmployeeItem>> Handle(Command command, CancellationToken cancellationToken)
        {
            if (!EmployeePolicy.ValidateName(command.FullName).TryGet(out var name, out var failure))
                return failure;
            var employee = new EmployeeEntity { FullName = name };
            db.Employees.Add(employee);
            await db.SaveChangesAsync(cancellationToken); // IDENTITY: the database gives the id on INSERT
            return (await db.EmployeeItemAsync(employee.Id, cancellationToken))!;
        }
    }
}
