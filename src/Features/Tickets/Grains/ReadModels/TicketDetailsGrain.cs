using Continuum.CSharpFunctionalExtensions;
using Continuum.Streaming;
using Continuum.Streaming.Orleans;

using Helpdesk.SharedKernel;
using Helpdesk.Tickets.Abstractions.ReadModels;
using Helpdesk.Tickets.Abstractions.TicketAggregate;

using Microsoft.Extensions.Logging;

namespace Helpdesk.Tickets.Grains.ReadModels;

/// <summary>Projects one ticket's events into its details. The stream provider activates the grain whose key is the ticket's ID.</summary>
[ImplicitStreamSubscription(TicketProjections.TicketNamespace)]
[GrainType("ticketDetails")]
public sealed class TicketDetailsGrain(
    [PersistentState("ticketDetails", HelpdeskStorage.ProjectionsStorageName)] IPersistentState<TicketDetailsState> storage,
    ILogger<TicketDetailsGrain> logger)
    : ProjectionGrain<TicketDetailsGrain, TicketDetailsState>(storage, logger), ITicketDetailsGrain
{
    public Task<Result<TicketDetails>> GetDetailsAsync()
        => Task.FromResult(State.Details is { } details
            ? Result.Success(details)
            : Result.Failure<TicketDetails>(RequestErrors.NewNotFound("The ticket was not found.")));
}

[GenerateSerializer]
public sealed class TicketDetailsState : HandlerProjectionState<TicketDetailsState>
{
    public TicketDetailsState()
    {
        On<TicketOpened>(Apply);
        On<TicketAssigned>(Apply);
        On<TicketClosed>(Apply);
    }

    /// <summary>The ticket, or <see langword="null"/> until its first event arrives.</summary>
    [Id(0)] public TicketDetails? Details { get; set; }

    private bool Apply(TicketOpened evt, IStreamedEvent<object> streamedEvent)
    {
        Details = new TicketDetails(evt.TicketId, evt.Title, evt.CustomerEmail, evt.Priority, AssignedTo: null, evt.OccurredAt, ClosedAt: null);
        return true;
    }

    private bool Apply(TicketAssigned evt, IStreamedEvent<object> streamedEvent)
    {
        if (Details is null)
        {
            return false;
        }

        Details = Details with { AssignedTo = evt.AssignedTo };
        return true;
    }

    private bool Apply(TicketClosed evt, IStreamedEvent<object> streamedEvent)
    {
        if (Details is null)
        {
            return false;
        }

        Details = Details with { ClosedAt = evt.OccurredAt };
        return true;
    }
}
