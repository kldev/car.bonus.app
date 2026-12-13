using Calculations.Api.Common;
using Calculations.Api.Persistence.Entities;
using Calculations.Domain;
using Calculations.Domain.Payroll;
using Microsoft.EntityFrameworkCore;

namespace Calculations.Api.Persistence;

/// <summary>Action codes of hr.payroll_month_log.</summary>
public static class PayrollMonthActions
{
    public const string Calculated = "calculated";
    public const string Closed = "closed";
    public const string Reopened = "reopened";
}

/// <summary>
/// The payroll month row is the lock every write of a month takes: calculation, closing, reopening, car status and
/// assignment changes. WITH (UPDLOCK, HOLDLOCK, ROWLOCK) holds it to the end of the transaction - the same hint
/// Hibernate's PESSIMISTIC_WRITE gives the Quarkus backend - so a close waits for a running calculation and the other way round.
/// Must run inside the command's transaction (<see cref="Common.Messaging.TransactionBehavior{TMessage,TResponse}"/>).
/// </summary>
public sealed class PayrollMonthStore(HrDbContext db, CurrentPerson person, TimeProvider clock)
{
    public Task<PayrollMonthEntity?> LockAsync(YearMonth month, CancellationToken ct) =>
        db
            .PayrollMonths.FromSql(
                $"SELECT month_start, closed_at, closed_by FROM hr.payroll_month WITH (UPDLOCK, HOLDLOCK, ROWLOCK) WHERE month_start = {month.FirstDay}"
            )
            .SingleOrDefaultAsync(ct);

    /// <summary>
    /// Closed months from <paramref name="from"/> on, locked to the end of the transaction - a car status or assignment change
    /// checks them, so a month cannot be closed between the check and the write.
    /// </summary>
    public async Task<IReadOnlyList<YearMonth>> LockClosedFromAsync(YearMonth from, CancellationToken ct)
    {
        var rows = await db
            .PayrollMonths.FromSql(
                $"SELECT month_start, closed_at, closed_by FROM hr.payroll_month WITH (UPDLOCK, HOLDLOCK, ROWLOCK) WHERE month_start >= {from.FirstDay} AND closed_at IS NOT NULL"
            )
            .ToListAsync(ct);
        return [.. rows.Select(r => YearMonth.From(r.MonthStart)).Order()];
    }

    /// <summary>First calculation of a month: the row is inserted at once, in this transaction - and so locked.</summary>
    public async Task<PayrollMonthEntity> CreateAsync(YearMonth month, CancellationToken ct)
    {
        var entity = new PayrollMonthEntity { MonthStart = month.FirstDay };
        db.PayrollMonths.Add(entity);
        await db.SaveChangesAsync(ct);
        return entity;
    }

    public void Log(YearMonth month, string action, string? detail) =>
        db.PayrollMonthLog.Add(
            new PayrollMonthLogEntity
            {
                MonthStart = month.FirstDay,
                ActionCode = action,
                ActedAt = clock.UtcNowToSecond(),
                ActedBy = person.Login,
                Detail = detail,
            }
        );

    public static PayrollMonth ToDomain(PayrollMonthEntity entity) =>
        PayrollMonth.Reconstitute(
            YearMonth.From(entity.MonthStart),
            entity.ClosedAt is { } at ? new DateTimeOffset(DateTime.SpecifyKind(at, DateTimeKind.Utc)) : null,
            entity.ClosedBy
        );

    /// <summary>Copies the domain month's state to its row.</summary>
    public static void Apply(PayrollMonth month, PayrollMonthEntity entity)
    {
        entity.ClosedAt = month.ClosedAt?.UtcDateTime;
        entity.ClosedBy = month.ClosedBy;
    }
}
