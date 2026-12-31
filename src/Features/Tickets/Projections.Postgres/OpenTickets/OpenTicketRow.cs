namespace Helpdesk.Tickets.Projections.Postgres.OpenTickets;

/// <summary>One ticket that is not closed.</summary>
public sealed class OpenTicketRow
{
    public required string TicketId { get; init; }

    public required string Title { get; set; }

    public required string Priority { get; set; }

    /// <summary>The support agent, or <see langword="null"/> until the ticket is assigned.</summary>
    public string? AssignedTo { get; set; }

    /// <summary>When the ticket was opened, in UTC, which is the only offset Postgres keeps.</summary>
    public DateTimeOffset OpenedAt { get; set; }
}
