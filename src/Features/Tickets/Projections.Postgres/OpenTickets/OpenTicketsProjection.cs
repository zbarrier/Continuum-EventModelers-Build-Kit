using Helpdesk.ReadModels.Postgres;
using Helpdesk.Tickets.Abstractions.TicketAggregate;

using Microsoft.EntityFrameworkCore;

namespace Helpdesk.Tickets.Projections.Postgres.OpenTickets;

/// <summary>Keeps one <see cref="OpenTicketRow"/> per ticket that is not closed.</summary>
public sealed class OpenTicketsProjection(IDbContextFactory<TicketsReadModelsContext> contextFactory)
    : PostgresProjection<TicketsReadModelsContext>(contextFactory), IOpenTicketsProjection
{
    protected override async Task ApplyAsync(TicketsReadModelsContext context, IReadOnlyList<object> events, CancellationToken cancellationToken)
    {
        var ticketIds = events.OfType<TicketEvent>().Select(evt => evt.TicketId).Distinct().ToArray();
        var tickets = await context.OpenTickets
            .Where(row => ticketIds.Contains(row.TicketId))
            .ToDictionaryAsync(row => row.TicketId, cancellationToken);

        foreach (var evt in events)
        {
            switch (evt)
            {
                case TicketOpened opened when !tickets.ContainsKey(opened.TicketId):
                    var ticket = new OpenTicketRow
                    {
                        TicketId = opened.TicketId,
                        Title = opened.Title,
                        Priority = opened.Priority,
                        OpenedAt = opened.OccurredAt.ToUniversalTime()
                    };
                    context.OpenTickets.Add(ticket);
                    tickets.Add(ticket.TicketId, ticket);
                    break;

                case TicketAssigned assigned when tickets.TryGetValue(assigned.TicketId, out var open):
                    open.AssignedTo = assigned.AssignedTo;
                    break;

                case TicketClosed closed when tickets.Remove(closed.TicketId, out var open):
                    context.OpenTickets.Remove(open);
                    break;
            }
        }
    }
}
