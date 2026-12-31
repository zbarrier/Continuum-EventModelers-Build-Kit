using Continuum.Streaming;

using Microsoft.EntityFrameworkCore;

namespace Helpdesk.ReadModels.Postgres;

/// <summary>
///     The checkpoint store of the subscriptions that run a <see cref="PostgresProjection{TContext}"/>. It reads and writes the
///     same <see cref="ProjectionCheckpoint"/> the projection saves with each batch, so the subscription resumes right after
///     the last batch saved.
/// </summary>
/// <remarks>
///     The subscription also stores its checkpoint now and then, and its position can be past the last event projected
///     (events the filter skipped), so the store only ever moves the checkpoint forward.
/// </remarks>
public sealed class PostgresCheckpointStore<TContext>(IDbContextFactory<TContext> contextFactory) : ICheckpointStore<ulong>
    where TContext : ProjectionDbContext
{
    public async Task<ulong?> GetLastCheckpointAsync(CheckpointKey key, CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        var checkpoint = await context.ProjectionCheckpoints.FindAsync([key.ToString()], cancellationToken);
        return checkpoint?.Position;
    }

    public async Task StoreCheckpointAsync(CheckpointKey key, ulong streamPosition, CancellationToken cancellationToken = default)
    {
        while (true)
        {
            await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
            var checkpoint = await context.ProjectionCheckpoints.FindAsync([key.ToString()], cancellationToken);
            if (checkpoint is null)
            {
                context.ProjectionCheckpoints.Add(new ProjectionCheckpoint { Key = key.ToString(), Position = streamPosition });
            }
            else if (checkpoint.Position < streamPosition)
            {
                checkpoint.Position = streamPosition;
            }
            else
            {
                return;
            }

            try
            {
                await context.SaveChangesAsync(cancellationToken);
                return;
            }
            catch (DbUpdateException exception) when (exception is DbUpdateConcurrencyException || PostgresErrors.IsUniqueViolation(exception))
            {
                // The projection saved a batch in between; load its checkpoint again.
            }
        }
    }
}
