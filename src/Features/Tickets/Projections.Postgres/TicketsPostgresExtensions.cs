using Helpdesk.ReadModels.Postgres;
using Helpdesk.Tickets.Projections.Postgres.OpenTickets;

using Microsoft.Extensions.DependencyInjection;

namespace Helpdesk.Tickets.Projections.Postgres;

public static class TicketsPostgresExtensions
{
    /// <summary>Registers the domain's read models in Postgres. The Silo reads them and the Subscriptions Worker projects them.</summary>
    public static IServiceCollection AddTicketsPostgresReadModels(this IServiceCollection services, string connectionString)
        => services
            .AddPostgresReadModels<TicketsReadModelsContext>(connectionString, TicketsReadModelsContext.Schema, TicketReadModels.CheckpointStoreName)
            .AddSingleton<IOpenTicketsReader, OpenTicketsReader>()
            .AddSingleton<IOpenTicketsProjection, OpenTicketsProjection>();
}
