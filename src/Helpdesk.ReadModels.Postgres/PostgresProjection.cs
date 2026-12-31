using Continuum.Streaming;

using Helpdesk.SharedKernel.ReadModels;

using Microsoft.EntityFrameworkCore;

namespace Helpdesk.ReadModels.Postgres;

/// <summary>
///     Projects a subscription's batches of events into Postgres rows, saving each batch's rows and the subscription's
///     <see cref="ProjectionCheckpoint"/> in one transaction, so a batch is applied exactly once. Run it from a subscription
///     whose checkpoint store is a <see cref="PostgresCheckpointStore{TContext}"/> on the same context.
/// </summary>
/// <remarks>
///     A second writer (such as a second instance of the subscription) fails its save instead of overwriting. The failed
///     batch is retried, and skips the events already saved.
/// </remarks>
public abstract class PostgresProjection<TContext>(IDbContextFactory<TContext> contextFactory) : IEventProjection
    where TContext : ProjectionDbContext
{
    public async Task ProjectAsync(CheckpointKey checkpointKey, IReadOnlyList<ProjectedEvent> events,
        CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);

        var key = checkpointKey.ToString();
        var checkpoint = await context.ProjectionCheckpoints.FindAsync([key], cancellationToken);
        var loadedPosition = checkpoint?.Position;
        var newEvents = loadedPosition is null ? events : events.Where(projected => projected.Position > loadedPosition).ToArray();
        if (newEvents.Count == 0)
        {
            return;
        }

        await ApplyAsync(context, newEvents.Select(projected => projected.Event).ToArray(), cancellationToken);

        if (checkpoint is null)
        {
            checkpoint = new ProjectionCheckpoint { Key = key };
            context.ProjectionCheckpoints.Add(checkpoint);
        }
        checkpoint.Position = newEvents[^1].Position;

        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (PostgresErrors.IsUniqueViolation(exception))
        {
            // Another writer that saved the same events has already inserted the rows. Without one, the row is a duplicate
            // that every retry would fail on, so the original exception is thrown.
            await using var current = await contextFactory.CreateDbContextAsync(cancellationToken);
            var currentCheckpoint = await current.ProjectionCheckpoints.FindAsync([key], cancellationToken);
            if (currentCheckpoint?.Position != loadedPosition)
            {
                throw new DbUpdateConcurrencyException($"Another writer moved the checkpoint {key} while the batch was saved.", exception);
            }
            throw;
        }
    }

    public bool IsTransient(Exception exception) => PostgresErrors.IsTransient(exception);

    /// <summary>
    ///     Applies the events, in order, to the rows they change in <paramref name="context"/>, which the projection saves
    ///     afterwards. Load the batch's rows in one query, and don't call <c>SaveChangesAsync</c> or <c>ExecuteUpdateAsync</c>.
    /// </summary>
    protected abstract Task ApplyAsync(TContext context, IReadOnlyList<object> events, CancellationToken cancellationToken);
}
