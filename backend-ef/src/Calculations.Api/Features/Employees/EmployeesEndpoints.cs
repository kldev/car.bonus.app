using Calculations.Api.Common.Endpoints;

namespace Calculations.Api.Features.Employees;

internal sealed class EmployeesEndpoints : IEndpointGroup
{
    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("").WithTags("Employees");
        GetEmployees.Map(group);
        GetEmployee.Map(group);
        CreateEmployee.Map(group);
        RenameEmployee.Map(group);
        DeleteEmployee.Map(group);
    }
}
