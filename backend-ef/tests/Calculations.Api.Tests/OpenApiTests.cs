using System.Net;
using Calculations.Api.Common;

namespace Calculations.Api.Tests;

/// <summary>The OpenAPI document is built on request - only fetching it shows that generation works for every endpoint.</summary>
[Collection(ApiTestGroup.Name)]
public sealed class OpenApiTests(ApiFactory api)
{
    [Fact]
    public async Task Document_lists_every_endpoint_with_one_schema_per_slice_type()
    {
        var client = api.CreateClient();
        var document = await (await client.GetAsync(ApiEndpoints.OpenApiV1, TestContext.Current.CancellationToken)).ReadAsync(
            HttpStatusCode.OK
        );

        var paths = document.GetProperty("paths").EnumerateObject().Select(p => p.Name).ToList();
        Assert.Equal(
            [
                "/api/assignments",
                "/api/assignments/{id}",
                "/api/car-bonus/{month}",
                "/api/car-bonus/{month}/calculate",
                "/api/car-bonus/{month}/employees/{employeeId}/days",
                "/api/car-bonus/{month}/preview",
                "/api/employees",
                "/api/employees/{employeeId}/car-status",
                "/api/employees/{employeeId}/car-status/{effectiveFrom}",
                "/api/employees/{id}",
                "/api/payroll-months",
                "/api/payroll-months/{month}/close",
                "/api/payroll-months/{month}/log",
                "/api/payroll-months/{month}/reopen",
                "/api/projects",
                "/api/projects/{code}",
            ],
            paths.Order(StringComparer.Ordinal)
        );

        // nested slice types are named after their slice: two "Item" records must not collapse into one schema
        var schemas = document.GetProperty("components").GetProperty("schemas").EnumerateObject().Select(s => s.Name).ToList();
        Assert.Contains("GetPayrollMonthsItem", schemas);
        Assert.Contains("GetPayrollMonthLogItem", schemas);
        Assert.Contains("GetCarStatusPeriodsItem", schemas);
        Assert.Contains("CreateEmployeeRequest", schemas);
        Assert.Contains("RenameEmployeeRequest", schemas);
        Assert.DoesNotContain("Item", schemas);
        Assert.DoesNotContain("Request", schemas);
    }
}
