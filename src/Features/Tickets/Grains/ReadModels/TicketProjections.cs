using Helpdesk.Tickets.Abstractions.TicketAggregate;

namespace Helpdesk.Tickets.Grains.ReadModels;

/// <summary>
///     The stream provider that delivers each ticket's events to <see cref="TicketDetailsGrain"/>. A per-key projection added later
///     needs a provider of its own, because this one doesn't deliver the events it has already read again.
/// </summary>
public static class TicketProjections
{
    public const string ProviderName = "TicketProjections";

    /// <summary>The stream namespace a projection subscribes to. The stream's key, and so the projection's, is the ticket ID.</summary>
    public const string TicketNamespace = ProviderName + ":" + TicketStreams.Category;
}
