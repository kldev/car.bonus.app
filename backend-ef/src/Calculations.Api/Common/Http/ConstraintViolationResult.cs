using System.Reflection;
using Microsoft.AspNetCore.Http.Metadata;

namespace Calculations.Api.Common.Http;

/// <summary>
/// 400 for a request body that breaks its shape rules - the same JSON as Quarkus/Hibernate Validator
/// ({"title":"Constraint Violation","status":400,"violations":[{"field","message"}]}), so the frontend sees one format.
/// </summary>
public sealed record ConstraintViolationBody(string Title, int Status, IReadOnlyList<Violation> Violations);

public sealed record Violation(string Field, string Message);

public sealed class ConstraintViolationResult(params IReadOnlyList<Violation> violations)
    : IResult,
        IStatusCodeHttpResult,
        IEndpointMetadataProvider
{
    public int? StatusCode => StatusCodes.Status400BadRequest;

    public Task ExecuteAsync(HttpContext httpContext)
    {
        httpContext.Response.StatusCode = StatusCodes.Status400BadRequest;
        return httpContext.Response.WriteAsJsonAsync(
            new ConstraintViolationBody("Constraint Violation", StatusCodes.Status400BadRequest, violations),
            cancellationToken: httpContext.RequestAborted
        );
    }

    public static void PopulateMetadata(MethodInfo method, EndpointBuilder builder) =>
        builder.Metadata.Add(
            new ProducesResponseTypeMetadata(StatusCodes.Status400BadRequest, typeof(ConstraintViolationBody), ["application/json"])
        );
}
