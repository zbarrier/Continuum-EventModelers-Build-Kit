using Raven.Client.Documents.Indexes;

namespace Helpdesk.Tickets.Projections.RavenDB.OpenTickets;

/// <summary>The open tickets, to sort by when they were opened. RavenDB updates it shortly after a document is saved.</summary>
public sealed class OpenTicketsIndex : AbstractIndexCreationTask<OpenTicketDocument>
{
    public OpenTicketsIndex()
    {
        Map = tickets => from ticket in tickets
                         select new
                         {
                             ticket.OpenedAt,
                             ticket.TicketId
                         };
    }

    public override string IndexName => "OpenTickets/ByOpenedAt";
}
