using Calculations.Api.Common.Endpoints;

namespace Calculations.Api.Features.CarStatus;

/// <summary>/api/employees/{employeeId}/car-status - the operator saves changes "from a day", the view works out the periods.</summary>
internal sealed class CarStatusEndpoints : IEndpointGroup
{
    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("").WithTags("Car status");
        GetCarStatusPeriods.Map(group);
        SetCarStatus.Map(group);
        DeleteCarStatus.Map(group);
    }
}
