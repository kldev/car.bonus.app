using System.Net;

namespace Calculations.Api.Tests;

/// <summary>The OpenAPI document is built on request - only fetching it shows that generation works for every endpoint.</summary>
[Collection(ApiTestGroup.Name)]
public sealed class OpenApiTests(ApiFactory api)
{
    [Fact]
    public async Task Document_lists_every_endpoint_with_one_schema_per_slice_type()
    {
        var client = api.CreateClient();
        var document = await (await client.GetAsync("/openapi/v1.json", TestContext.Current.CancellationToken)).ReadAsync(
            HttpStatusCode.OK
        );

        var paths = document.GetProperty("paths").EnumerateObject().Select(p => p.Name).ToList();
        Assert.Equal(
            [
                "/api/car-bonus/{month}",
                "/api/car-bonus/{month}/calculate",
                "/api/car-bonus/{month}/employees/{employeeId}/days",
                "/api/car-bonus/{month}/preview",
                "/api/payroll-months",
                "/api/payroll-months/{month}/close",
                "/api/payroll-months/{month}/log",
                "/api/payroll-months/{month}/reopen",
            ],
            paths.Order(StringComparer.Ordinal)
        );

        // nested slice types are named after their slice: two "Item" records must not collapse into one schema
        var schemas = document.GetProperty("components").GetProperty("schemas").EnumerateObject().Select(s => s.Name).ToList();
        Assert.Contains("GetPayrollMonthsItem", schemas);
        Assert.Contains("GetPayrollMonthLogItem", schemas);
        Assert.DoesNotContain("Item", schemas);
    }
}
