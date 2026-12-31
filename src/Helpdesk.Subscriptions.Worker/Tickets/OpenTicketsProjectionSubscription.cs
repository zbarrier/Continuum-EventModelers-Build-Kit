using Continuum.Streaming;
using Continuum.Streaming.Orleans.KurrentDB;
using Continuum.Streaming.Orleans.KurrentDB.Extensions;
using Continuum.Streaming.Orleans.KurrentDB.SelfHostedSubscriptions;
using Continuum.Streaming.Orleans.KurrentDB.SelfHostedSubscriptions.Configuration;

using Helpdesk.SharedKernel.ReadModels;
using Helpdesk.Tickets.Abstractions.TicketAggregate;
using Helpdesk.Tickets.Projections;

using KurrentDB.Client;

namespace Helpdesk.Subscriptions.Worker.Tickets;

/// <summary>Runs the open tickets projection on every ticket's events.</summary>
public sealed class OpenTicketsProjectionSubscription(IServiceProvider serviceProvider, IOpenTicketsProjection projection)
    : KurrentDBAllStreamCatchupSubscription<OpenTicketsProjectionSubscription, KurrentDBCatchupSubscriptionOptions>(serviceProvider)
{
    public override IEventFilter? Filter => StreamFilter.Prefix(TicketStreams.Prefix);

    protected override Task OnNextBatchAsync(List<IStreamedEvent<object>> streamEvents)
        => projection.ProjectAsync(CheckpointKey,
            [.. streamEvents.Select(e => new ProjectedEvent(e.Cursor.ToKurrentDBPosition(e.StreamName.Value), e.Event))]);

    protected override bool IsTransient(Exception exception) => projection.IsTransient(exception) || base.IsTransient(exception);
}
