using System.Net;
using Calculations.Api.Common;

namespace Calculations.Api.Tests;

/// <summary>The endpoints the Docker HEALTHCHECK and compose depend on.</summary>
[Collection(ApiTestGroup.Name)]
public sealed class HealthTests(ApiFactory api)
{
    [Theory]
    [InlineData(ApiEndpoints.Health.Live)]
    [InlineData(ApiEndpoints.Health.Ready)]
    public async Task Health_endpoint_answers_healthy(string path)
    {
        var response = await api.CreateClient().GetAsync(path, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }
}
