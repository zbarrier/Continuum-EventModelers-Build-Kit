using Helpdesk.Tickets.Abstractions.TicketAggregate;

namespace Helpdesk.Tickets.Automations;

/// <summary>The stream provider that delivers each ticket's events to its automations, such as <c>TicketAssignerGrain</c>.</summary>
/// <remarks>
///     It is separate from the projections' provider, with its own checkpoint, so rebuilding a read model never runs an
///     automation again.
/// </remarks>
public static class TicketReactors
{
    public const string ProviderName = "TicketReactors";

    /// <summary>The stream namespace an automation subscribes to. The stream's key, and so the automation's, is the ticket ID.</summary>
    public const string TicketNamespace = ProviderName + ":" + TicketStreams.Category;
}
