using Continuum.CSharpFunctionalExtensions;
using Continuum.CSharpFunctionalExtensions.Orleans;
using Continuum.Domain.Orleans;

using Helpdesk.SharedKernel;
using Helpdesk.Tickets.Abstractions.TicketAggregate;

using Microsoft.Extensions.Logging;

using Orleans.Providers;

namespace Helpdesk.Tickets.Grains.TicketAggregate;

/// <summary>The ticket's shared parts. Each command, with the state change of its event, is in its own file in <c>Slices</c>.</summary>
/// <remarks>The grain type is also the prefix of the ticket's KurrentDB stream, <c>ticket-{ticketId}</c>.</remarks>
[GrainType(TicketStreams.Category)]
[LogConsistencyProvider(ProviderName = HelpdeskStorage.EventLogProvider)]
public sealed partial class TicketGrain
    : EventDrivenStateMachineGrain<TicketState, TicketEvent, TicketStatus, TicketCommand>, ITicketGrain
{
    private readonly Func<Exception, Error> _grainCallErrorHandler;

    public TicketGrain(IServiceProvider serviceProvider, ILogger<TicketGrain> logger)
        : base(serviceProvider, HelpdeskStorage.KurrentDBConnectionName)
        => _grainCallErrorHandler = ex => GlobalGrainErrorHandler.Default(ex, logger);
}

public enum TicketStatus
{
    None,
    Open,
    Assigned,
    Closed
}

public enum TicketCommand
{
    OpenTicket,
    AssignTicket,
    CloseTicket
}

/// <summary>What the ticket's commands need to decide. What people read is in the read models.</summary>
[GenerateSerializer]
public sealed partial class TicketState : EventDrivenStateMachineState<TicketState, TicketEvent, TicketStatus, TicketCommand>
{
    public TicketState() : base(TicketStatus.None) { }

    protected override void ConfigureEventHandlers()
    {
        On<TicketOpened>(Handle);
        On<TicketAssigned>(Handle);
        On<TicketClosed>(Handle);
    }

    protected override void ConfigureStateMachine()
    {
        StateMachine.Configure(TicketStatus.None)
            .Permit(TicketCommand.OpenTicket, TicketStatus.Open);
        StateMachine.Configure(TicketStatus.Open)
            .Permit(TicketCommand.AssignTicket, TicketStatus.Assigned)
            .Permit(TicketCommand.CloseTicket, TicketStatus.Closed);
        StateMachine.Configure(TicketStatus.Assigned)
            .Permit(TicketCommand.CloseTicket, TicketStatus.Closed);
    }
}
