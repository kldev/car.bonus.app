using Calculations.Api.Common;
using Calculations.Api.Common.Http;
using Calculations.Api.Features.Employees.Data;
using Calculations.Api.Persistence;
using Calculations.Domain;
using Calculations.Domain.Staff;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace Calculations.Api.Features.Employees;

/// <summary>PUT /api/employees/{id} {"fullName"} - the changed employee; 400 before 404, like the Quarkus API.</summary>
public static class RenameEmployee
{
    public sealed record Request(string? FullName);

    public sealed record Command(int Id, string? FullName) : ICommand<Result<EmployeeItem>>;

    internal static void Map(RouteGroupBuilder group) =>
        group.MapPut(ApiEndpoints.Employees.ById, Endpoint).WithName("Rename employee").WithSummary("Change an employee's full name");

    private static async Task<Results<Ok<EmployeeItem>, ProblemResult>> Endpoint(
        int id,
        Request? request,
        ISender sender,
        CancellationToken ct
    ) => (await sender.Send(new Command(id, request?.FullName), ct)).ToOk();

    public sealed class Handler(HrDbContext db) : ICommandHandler<Command, Result<EmployeeItem>>
    {
        public async ValueTask<Result<EmployeeItem>> Handle(Command command, CancellationToken cancellationToken)
        {
            if (!EmployeePolicy.ValidateName(command.FullName).TryGet(out var name, out var failure))
                return failure;
            var employee = await db.Employees.SingleOrDefaultAsync(e => e.Id == command.Id, cancellationToken);
            if (employee is null)
                return StaffProblems.EmployeeNotFound(command.Id);
            employee.FullName = name;
            await db.SaveChangesAsync(cancellationToken);
            return (await db.EmployeeItemAsync(command.Id, cancellationToken))!;
        }
    }
}
