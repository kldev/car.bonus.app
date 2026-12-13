using Xunit.Sdk;

namespace Calculations.Domain.Tests;

/// <summary>Assertions on <see cref="Result{T}"/>: <c>result.Ok()</c> for the value, <c>result.Failure().Is&lt;Conflict&gt;()</c> for a refusal.</summary>
internal static class ResultAssertions
{
    public static T Ok<T>(this Result<T> result)
        where T : notnull =>
        result switch
        {
            T value => value,
            Failure failure => throw FailException.ForFailure(
                $"Expected success, got {failure.Value?.GetType().Name}: {string.Join("; ", failure.Problems.Select(p => p.Detail))}"
            ),
        };

    public static Failure Failure<T>(this Result<T> result)
        where T : notnull =>
        result switch
        {
            T value => throw FailException.ForFailure($"Expected a failure, got success: {value}"),
            Failure failure => failure,
        };

    /// <summary>Asserts the failure's case (InvalidData, NotFound, Conflict, MissingConfiguration) and returns the failure for its problems.</summary>
    public static Failure Is<TCase>(this Failure failure)
    {
        Assert.IsType<TCase>(failure.Value);
        return failure;
    }
}
