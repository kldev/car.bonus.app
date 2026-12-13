using Microsoft.AspNetCore.OpenApi;

namespace Calculations.Api.Startup.Services;

public static class OpenApiServices
{
    extension(WebApplicationBuilder builder)
    {
        /// <summary>OpenAPI document at /openapi/v1.json with one schema per slice type.</summary>
        public void AddHrOpenApi()
        {
            builder.Services.AddOpenApi(options =>
            {
                // Slice types are nested (GetPayrollMonths.Item): name the schema after the slice, or every slice's Item collapses into one.
                options.CreateSchemaReferenceId = type =>
                    type.Type is { IsNested: true, DeclaringType: { } slice }
                        ? slice.Name + type.Type.Name
                        : OpenApiOptions.CreateDefaultSchemaReferenceId(type);
            });
        }
    }
}
