namespace Helpdesk.Tickets.Projections.RavenDB.OpenTickets;

/// <summary>One ticket that is not closed.</summary>
public sealed class OpenTicketDocument
{
    /// <summary>The document ID, <c>OpenTickets/{ticketId}</c>.</summary>
    public string Id { get; set; } = "";

    public string TicketId { get; set; } = "";

    public string Title { get; set; } = "";

    public string Priority { get; set; } = "";

    /// <summary>The support agent, or <see langword="null"/> until the ticket is assigned.</summary>
    public string? AssignedTo { get; set; }

    /// <summary>When the ticket was opened, in UTC, so the index sorts tickets in time order.</summary>
    public DateTimeOffset OpenedAt { get; set; }

    public static string IdFor(string ticketId) => $"OpenTickets/{ticketId}";
}
