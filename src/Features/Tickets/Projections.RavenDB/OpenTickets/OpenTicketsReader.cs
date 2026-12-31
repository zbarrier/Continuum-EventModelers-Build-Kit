using Helpdesk.Tickets.Abstractions.ReadModels;

using Raven.Client.Documents;
using Raven.Client.Documents.Linq;
using Raven.Client.Documents.Session;

namespace Helpdesk.Tickets.Projections.RavenDB.OpenTickets;

public sealed class OpenTicketsReader(IDocumentStore store) : IOpenTicketsReader
{
    public async Task<OpenTicketsPage> GetPageAsync(int skip, int take, CancellationToken cancellationToken = default)
    {
        using var session = store.OpenAsyncSession(new SessionOptions { NoTracking = true });

        var tickets = await session.Query<OpenTicketDocument, OpenTicketsIndex>()
            .Statistics(out var statistics)
            .OrderBy(ticket => ticket.OpenedAt).ThenBy(ticket => ticket.TicketId)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);
        return new OpenTicketsPage(
            [.. tickets.Select(ticket => new OpenTicket(ticket.TicketId, ticket.Title, ticket.Priority, ticket.AssignedTo, ticket.OpenedAt))],
            checked((int)statistics.TotalResults));
    }
}
