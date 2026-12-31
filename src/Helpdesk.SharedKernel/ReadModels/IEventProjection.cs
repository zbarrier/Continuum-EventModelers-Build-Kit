using Continuum.Streaming;

namespace Helpdesk.SharedKernel.ReadModels;

/// <summary>An event to project, with its position in the subscription.</summary>
/// <param name="Position">The event's position, which a later event's is always greater than.</param>
/// <param name="Event">The event.</param>
public readonly record struct ProjectedEvent(ulong Position, object Event);

/// <summary>
///     Projects a subscription's batches of events into a read model store, saving each batch's changes and the
///     subscription's checkpoint in one transaction, so a batch is applied exactly once.
/// </summary>
public interface IEventProjection
{
    /// <summary>Applies the events after the subscription's checkpoint and saves them with the position of the last event.</summary>
    /// <param name="checkpointKey">The checkpoint of the subscription and connection the events are from.</param>
    /// <param name="events">The batch's events, in position order.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    Task ProjectAsync(CheckpointKey checkpointKey, IReadOnlyList<ProjectedEvent> events, CancellationToken cancellationToken = default);

    /// <summary>Whether a batch that failed with <paramref name="exception"/> may succeed when it is retried.</summary>
    bool IsTransient(Exception exception);
}
