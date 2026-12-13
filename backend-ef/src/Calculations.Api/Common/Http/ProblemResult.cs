using System.Reflection;
using Calculations.Domain;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.Extensions.Options;

namespace Calculations.Api.Common.Http;

/// <summary>application/problem+json body - the same shape as the Quarkus backend (DomainExceptionMapper).</summary>
public sealed record ProblemBody(string Type, string Title, int Status, IReadOnlyList<Problem> Problems);

/// <summary>A domain <see cref="Failure"/> as an HTTP result: 400 / 404 / 409 / 422 with application/problem+json.</summary>
public sealed class ProblemResult(Failure failure) : IResult, IStatusCodeHttpResult, IEndpointMetadataProvider
{
    private const string ContentType = "application/problem+json";

    private readonly (int Status, string Title) _kind = failure switch
    {
        InvalidData => (StatusCodes.Status400BadRequest, "Niepoprawne dane"),
        // qualified: the global using of HttpResults also brings NotFound and Conflict (the compiler reports them ambiguous)
        // ReSharper disable RedundantNameQualifier
        Calculations.Domain.NotFound => (StatusCodes.Status404NotFound, "Nie znaleziono"),
        Calculations.Domain.Conflict => (StatusCodes.Status409Conflict, "Operacja niedozwolona w tym stanie"),
        // ReSharper restore RedundantNameQualifier
        MissingConfiguration => (StatusCodes.Status422UnprocessableEntity, "Brak konfiguracji do wyliczenia"),
    };

    public int? StatusCode => _kind.Status;

    public Task ExecuteAsync(HttpContext httpContext)
    {
        var json = httpContext.RequestServices.GetRequiredService<IOptions<JsonOptions>>().Value.SerializerOptions;
        httpContext.Response.StatusCode = _kind.Status;
        return httpContext.Response.WriteAsJsonAsync(
            new ProblemBody("about:blank", _kind.Title, _kind.Status, failure.Problems),
            json,
            ContentType,
            httpContext.RequestAborted
        );
    }

    public static void PopulateMetadata(MethodInfo method, EndpointBuilder builder)
    {
        foreach (var status in new[] { 400, 404, 409, 422 })
            builder.Metadata.Add(new ProducesResponseTypeMetadata(status, typeof(ProblemBody), [ContentType]));
    }
}

/// <summary>Turns a domain result into the endpoint's typed HTTP result.</summary>
public static class ResultHttp
{
    extension<T>(Result<T> result)
        where T : notnull
    {
        public Results<Ok<T>, ProblemResult> ToOk() =>
            result.TryGet(out var value, out var failure) ? TypedResults.Ok(value) : new ProblemResult(failure);
    }

    extension(Result<Done> result)
    {
        public Results<NoContent, ProblemResult> ToNoContent() =>
            result.TryGet(out _, out var failure) ? TypedResults.NoContent() : new ProblemResult(failure);
    }
}
