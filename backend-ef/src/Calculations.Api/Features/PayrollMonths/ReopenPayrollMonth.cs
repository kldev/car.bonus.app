using Calculations.Api.Common;
using Calculations.Api.Common.Http;
using Calculations.Api.Persistence;
using Calculations.Domain;
using Calculations.Domain.Payroll;
using Mediator;

namespace Calculations.Api.Features.PayrollMonths;

/// <summary>
/// POST /api/payroll-months/{month}/reopen {"reason"} - only with a reason: a correction after payout is something
/// someone has to explain. 204; no reason = 400, a month that is not closed = 409.
/// </summary>
public static class ReopenPayrollMonth
{
    /// <summary>The reason's length (at least 10 characters) is a domain rule; here only presence and the column limit.</summary>
    public sealed record Request(string? Reason);

    public sealed record Command(YearMonth Month, string Reason) : ICommand<Result<Done>>;

    private const int ReasonMaxLength = 400;

    internal static void Map(RouteGroupBuilder group) =>
        group
            .MapPost(ApiEndpoints.PayrollMonths.Reopen, Endpoint)
            .WithName("Reopen payroll month")
            .WithSummary("Reopen a closed month with a reason");

    private static async Task<Results<NoContent, ProblemResult, ConstraintViolationResult>> Endpoint(
        string month,
        Request request,
        ISender sender,
        CancellationToken ct
    )
    {
        // field names as Hibernate Validator reports them in the Quarkus API (method.parameter.field)
        if (request.Reason is null)
            return new ConstraintViolationResult(new Violation("reopen.request.reason", "must not be null"));
        if (request.Reason.Length > ReasonMaxLength)
            return new ConstraintViolationResult(new Violation("reopen.request.reason", $"size must be between 0 and {ReasonMaxLength}"));
        if (!RouteValues.Month(month).TryGet(out var parsed, out var failure))
            return new ProblemResult(failure);
        var result = await sender.Send(new Command(parsed, request.Reason), ct);
        return result.TryGet(out _, out var refused) ? TypedResults.NoContent() : new ProblemResult(refused);
    }

    public sealed class Handler(PayrollMonthStore months) : ICommandHandler<Command, Result<Done>>
    {
        public async ValueTask<Result<Done>> Handle(Command command, CancellationToken cancellationToken)
        {
            var row = await months.LockAsync(command.Month, cancellationToken);
            if (
                !PayrollMonth
                    .RequireCalculated(command.Month, row is null ? null : PayrollMonthStore.ToDomain(row))
                    .TryGet(out var month, out var failure)
            )
                return failure;
            if (!month.Reopen(command.Reason).TryGet(out var reason, out var refused))
                return refused;
            PayrollMonthStore.Apply(month, row!);
            months.Log(command.Month, PayrollMonthActions.Reopened, reason);
            return Done.Value;
        }
    }
}
