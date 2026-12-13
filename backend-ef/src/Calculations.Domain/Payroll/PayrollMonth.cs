namespace Calculations.Domain.Payroll;

/// <summary>
/// Payroll month (hr.payroll_month): created by the first calculation, closed after payout.
/// A closed month is neither recalculated nor changed retroactively; reopening needs a reason.
/// The application checks the state while holding the month row lock, in the write transaction.
/// </summary>
public sealed class PayrollMonth
{
    public const int MinReasonLength = 10;

    private PayrollMonth(YearMonth month, DateTimeOffset? closedAt, string? closedBy)
    {
        Month = month;
        ClosedAt = closedAt;
        ClosedBy = closedBy;
    }

    public YearMonth Month { get; }

    public DateTimeOffset? ClosedAt { get; private set; }

    public string? ClosedBy { get; private set; }

    public bool IsClosed => ClosedAt is not null;

    /// <summary>The month's first calculation.</summary>
    public static PayrollMonth Open(YearMonth month) => new(month, null, null);

    public static PayrollMonth Reconstitute(YearMonth month, DateTimeOffset? closedAt, string? closedBy)
    {
        if ((closedAt is null) != (closedBy is null))
            throw new ArgumentException("closedAt and closedBy are set together", nameof(closedBy));
        return new PayrollMonth(month, closedAt, closedBy);
    }

    /// <summary>50112: only a calculated month can be closed - an empty month cannot be closed by a typo in the date.</summary>
    public static Result<PayrollMonth> RequireCalculated(YearMonth month, PayrollMonth? existing) =>
        existing is not null
            ? existing
            : Fail.Conflict(new Problem("payroll_month.not_calculated", null, $"Miesiąc {month} nie był liczony - najpierw wylicz bonus."));

    /// <summary>Before saving a result: a closed month is refused (50104 in the article).</summary>
    public Result<Done> EnsureOpenForCalculation() =>
        IsClosed
            ? Fail.Conflict(
                new Problem("payroll_month.closed", null, $"Miesiąc {Month} jest zamknięty - przeliczenie wymaga ponownego otwarcia.")
            )
            : Done.Value;

    /// <summary>50113: closing twice.</summary>
    public Result<Done> Close(string by, DateTimeOffset at)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(by);
        if (IsClosed)
            return Fail.Conflict(new Problem("payroll_month.already_closed", null, $"Miesiąc {Month} jest już zamknięty."));
        ClosedAt = at;
        ClosedBy = by;
        return Done.Value;
    }

    /// <summary>50122: reason shorter than <see cref="MinReasonLength"/>; 50123: the month is not closed. Returns the trimmed reason for the log.</summary>
    public Result<string> Reopen(string? reason)
    {
        var trimmed = reason?.Trim() ?? "";
        if (trimmed.Length < MinReasonLength)
        {
            return Fail.Invalid(
                new Problem(
                    "payroll_month.reopen_reason_required",
                    "#/reason",
                    $"Podaj powód ponownego otwarcia (co najmniej {MinReasonLength} znaków)."
                )
            );
        }
        if (!IsClosed)
            return Fail.Conflict(new Problem("payroll_month.not_closed", null, $"Miesiąc {Month} nie jest zamknięty."));
        ClosedAt = null;
        ClosedBy = null;
        return trimmed;
    }
}
