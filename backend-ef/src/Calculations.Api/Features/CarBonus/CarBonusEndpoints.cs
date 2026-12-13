using Calculations.Api.Common.Endpoints;

namespace Calculations.Api.Features.CarBonus;

/// <summary>/api/car-bonus/{month} - {month} is "2026-11" or any day of the month.</summary>
internal sealed class CarBonusEndpoints : IEndpointGroup
{
    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/car-bonus/{month}").WithTags("Car bonus");
        GetCarBonusMonth.Map(group);
        CalculateCarBonus.Map(group);
        PreviewCarBonus.Map(group);
        GetCarBonusDays.Map(group);
    }
}
