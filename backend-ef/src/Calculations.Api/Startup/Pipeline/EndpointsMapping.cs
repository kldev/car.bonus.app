using Calculations.Api.Common.Endpoints;
using Calculations.Api.Health;

namespace Calculations.Api.Startup.Pipeline;

public static class EndpointsMapping
{
    extension(WebApplication app)
    {
        /// <summary>Health checks, the OpenAPI document and every feature area's endpoints (<see cref="IEndpointGroup"/>).</summary>
        public void MapHrEndpoints()
        {
            app.MapHealthEndpoints();
            app.MapOpenApi();
            app.MapEndpoints();
        }
    }
}
