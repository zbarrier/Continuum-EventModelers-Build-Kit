namespace Helpdesk.Tickets.Abstractions.TicketAggregate;

/// <summary>How the tickets' event streams are named.</summary>
public static class TicketStreams
{
    /// <summary>The category of a ticket's stream, which is also the ticket's grain type.</summary>
    public const string Category = "ticket";

    /// <summary>What every ticket's stream name starts with. Projections and automations filter KurrentDB's events by it.</summary>
    public const string Prefix = Category + "-";
}
