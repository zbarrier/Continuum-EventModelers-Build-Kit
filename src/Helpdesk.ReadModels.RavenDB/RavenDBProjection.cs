using Continuum.Streaming;

using Helpdesk.SharedKernel.ReadModels;

using Raven.Client.Documents;
using Raven.Client.Documents.Session;
using Raven.Client.Exceptions;

namespace Helpdesk.ReadModels.RavenDB;

/// <summary>
///     Projects a subscription's batches of events into RavenDB documents, saving each batch's documents and the
///     subscription's <see cref="ProjectionCheckpoint"/> in one transaction, so a batch is applied exactly once. Run it from a
///     subscription whose checkpoint store is a <see cref="RavenDBCheckpointStore"/> on the same database.
/// </summary>
/// <remarks>
///     A second writer (such as a second instance of the subscription) fails its save instead of overwriting. The failed
///     batch is retried, and skips the events already saved.
/// </remarks>
public abstract class RavenDBProjection(IDocumentStore store) : IEventProjection
{
    public async Task ProjectAsync(CheckpointKey checkpointKey, IReadOnlyList<ProjectedEvent> events,
        CancellationToken cancellationToken = default)
    {
        using var session = store.OpenAsyncSession();
        session.Advanced.UseOptimisticConcurrency = true;

        var checkpointId = ProjectionCheckpoint.IdFor(checkpointKey);
        var checkpoint = await session.LoadAsync<ProjectionCheckpoint>(checkpointId, cancellationToken);
        var newEvents = checkpoint is null ? events : events.Where(projected => projected.Position > checkpoint.Position).ToArray();
        if (newEvents.Count == 0)
        {
            return;
        }

        await ApplyAsync(session, newEvents.Select(projected => projected.Event).ToArray(), cancellationToken);

        if (checkpoint is null)
        {
            checkpoint = new ProjectionCheckpoint { Id = checkpointId };
            await session.StoreAsync(checkpoint, string.Empty, checkpointId, cancellationToken);
        }
        checkpoint.Position = newEvents[^1].Position;

        await session.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    ///     Every RavenDB failure, including a concurrent save by another writer, so the batch waits until RavenDB is back
    ///     rather than stopping the subscription.
    /// </summary>
    public bool IsTransient(Exception exception) => exception is RavenException;

    /// <summary>Deletes a document the batch loaded or stored. RavenDB rejects deleting one that was only stored, so that one is forgotten instead.</summary>
    protected static void Delete(IAsyncDocumentSession session, object document)
    {
        if (string.IsNullOrEmpty(session.Advanced.GetChangeVectorFor(document)))
        {
            session.Advanced.Evict(document);
        }
        else
        {
            session.Delete(document);
        }
    }

    /// <summary>
    ///     Applies the events, in order, to the documents they change in <paramref name="session"/>, which the projection
    ///     saves afterwards. Load the batch's documents in one request, and store a new one with an empty change vector
    ///     (<c>StoreAsync(document, string.Empty, id)</c>), so a concurrent writer's document is never overwritten. Delete
    ///     one with <see cref="Delete"/>.
    /// </summary>
    protected abstract Task ApplyAsync(IAsyncDocumentSession session, IReadOnlyList<object> events, CancellationToken cancellationToken);
}
