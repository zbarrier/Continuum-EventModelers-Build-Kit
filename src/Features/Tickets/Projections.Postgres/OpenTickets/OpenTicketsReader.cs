using Helpdesk.Tickets.Abstractions.ReadModels;

using Microsoft.EntityFrameworkCore;

namespace Helpdesk.Tickets.Projections.Postgres.OpenTickets;

public sealed class OpenTicketsReader(IDbContextFactory<TicketsReadModelsContext> contextFactory) : IOpenTicketsReader
{
    public async Task<OpenTicketsPage> GetPageAsync(int skip, int take, CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);

        var totalCount = await context.OpenTickets.CountAsync(cancellationToken);
        var tickets = await context.OpenTickets
            .OrderBy(row => row.OpenedAt).ThenBy(row => row.TicketId)
            .Skip(skip)
            .Take(take)
            .Select(row => new OpenTicket(row.TicketId, row.Title, row.Priority, row.AssignedTo, row.OpenedAt))
            .ToArrayAsync(cancellationToken);
        return new OpenTicketsPage(tickets, totalCount);
    }
}
