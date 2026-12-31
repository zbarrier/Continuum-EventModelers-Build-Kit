using Helpdesk.SharedKernel;
using Helpdesk.Tickets.Abstractions;
using Helpdesk.Tickets.Abstractions.TicketAggregate;

namespace Helpdesk.Tickets.Tests;

/// <summary>The events the tests are given, with every value filled in.</summary>
internal static class TicketEvents
{
    public const string Agent = "agent-7";

    public static readonly DateTimeOffset At = new(2026, 3, 2, 9, 30, 0, TimeSpan.Zero);

    public static string NewTicketId() => TicketId.Format(Guid.CreateVersion7());

    public static TicketOpened Opened(string ticketId, string title = "Printer on fire", DateTimeOffset? at = null) => new()
    {
        TicketId = ticketId,
        Title = title,
        CustomerEmail = "dana@example.com",
        Priority = TicketPriority.High,
        InitiatedBy = CurrentUser.Anonymous,
        OccurredAt = at ?? At
    };

    public static TicketAssigned Assigned(string ticketId, string assignedTo = Agent, DateTimeOffset? at = null) => new()
    {
        TicketId = ticketId,
        AssignedTo = assignedTo,
        InitiatedBy = CurrentUser.Anonymous,
        OccurredAt = at ?? At.AddMinutes(5)
    };

    public static TicketClosed Closed(string ticketId, DateTimeOffset? at = null) => new()
    {
        TicketId = ticketId,
        InitiatedBy = CurrentUser.Anonymous,
        OccurredAt = at ?? At.AddHours(1)
    };
}
