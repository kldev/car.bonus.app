using Calculations.Api.Persistence;
using Calculations.Domain;
using Mediator;

namespace Calculations.Api.Common.Messaging;

/// <summary>
/// Every command runs in one database transaction: success = SaveChanges + COMMIT, a returned <see cref="Failure"/> or an
/// exception = ROLLBACK, so a refused calculation leaves the previous result and no new payroll month row behind
/// (the Quarkus handlers get the same from @Transactional). Queries do not go through it.
/// </summary>
public sealed class TransactionBehavior<TMessage, TResponse>(HrDbContext db) : IPipelineBehavior<TMessage, TResponse>
    where TMessage : ICommand<TResponse>
    where TResponse : IOutcome
{
    public async ValueTask<TResponse> Handle(
        TMessage message,
        MessageHandlerDelegate<TMessage, TResponse> next,
        CancellationToken cancellationToken
    )
    {
        if (db.Database.CurrentTransaction is not null)
            return await next(message, cancellationToken);

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var response = await next(message, cancellationToken);
        if (response.IsFailure)
        {
            await transaction.RollbackAsync(cancellationToken);
            db.ChangeTracker.Clear();
            return response;
        }

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return response;
    }
}
