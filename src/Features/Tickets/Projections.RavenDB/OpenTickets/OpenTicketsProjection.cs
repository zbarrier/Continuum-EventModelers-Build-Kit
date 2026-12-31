using Helpdesk.ReadModels.RavenDB;
using Helpdesk.Tickets.Abstractions.TicketAggregate;

using Raven.Client.Documents;
using Raven.Client.Documents.Session;

namespace Helpdesk.Tickets.Projections.RavenDB.OpenTickets;

/// <summary>Keeps one <see cref="OpenTicketDocument"/> per ticket that is not closed.</summary>
public sealed class OpenTicketsProjection(IDocumentStore store) : RavenDBProjection(store), IOpenTicketsProjection
{
    protected override async Task ApplyAsync(IAsyncDocumentSession session, IReadOnlyList<object> events, CancellationToken cancellationToken)
    {
        var ids = events.OfType<TicketEvent>().Select(evt => OpenTicketDocument.IdFor(evt.TicketId)).Distinct().ToArray();
        var tickets = await session.LoadAsync<OpenTicketDocument>(ids, cancellationToken);

        foreach (var evt in events)
        {
            switch (evt)
            {
                case TicketOpened opened when tickets[OpenTicketDocument.IdFor(opened.TicketId)] is null:
                    var ticket = new OpenTicketDocument
                    {
                        Id = OpenTicketDocument.IdFor(opened.TicketId),
                        TicketId = opened.TicketId,
                        Title = opened.Title,
                        Priority = opened.Priority,
                        OpenedAt = opened.OccurredAt.ToUniversalTime()
                    };
                    await session.StoreAsync(ticket, string.Empty, ticket.Id, cancellationToken);
                    tickets[ticket.Id] = ticket;
                    break;

                case TicketAssigned assigned when tickets[OpenTicketDocument.IdFor(assigned.TicketId)] is { } open:
                    open.AssignedTo = assigned.AssignedTo;
                    break;

                case TicketClosed closed when tickets[OpenTicketDocument.IdFor(closed.TicketId)] is { } open:
                    Delete(session, open);
                    tickets[open.Id] = null!;
                    break;
            }
        }
    }
}
