using Calculations.Api.Common.Endpoints;

namespace Calculations.Api.Startup.Pipeline;

public static class EndpointsMapping
{
    extension(WebApplication app)
    {
        /// <summary>The OpenAPI document and every feature area's endpoints (<see cref="IEndpointGroup"/>).</summary>
        public void MapHrEndpoints()
        {
            app.MapOpenApi();
            app.MapEndpoints();
        }
    }
}
