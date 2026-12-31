using Helpdesk.ReadModels.RavenDB;
using Helpdesk.Tickets.Projections.RavenDB.OpenTickets;

using Microsoft.Extensions.DependencyInjection;

namespace Helpdesk.Tickets.Projections.RavenDB;

public static class TicketsRavenDBExtensions
{
    /// <summary>
    ///     Registers the domain's read models in RavenDB, including every index in this project. The Silo reads them and the
    ///     Subscriptions Worker projects them. The host registers the document store.
    /// </summary>
    public static IServiceCollection AddTicketsRavenDBReadModels(this IServiceCollection services)
        => services
            .AddRavenDBReadModels(typeof(TicketsRavenDBExtensions).Assembly, TicketReadModels.CheckpointStoreName)
            .AddSingleton<IOpenTicketsReader, OpenTicketsReader>()
            .AddSingleton<IOpenTicketsProjection, OpenTicketsProjection>();
}
