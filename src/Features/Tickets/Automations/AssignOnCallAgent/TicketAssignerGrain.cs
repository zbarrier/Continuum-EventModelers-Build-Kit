using Continuum.CSharpFunctionalExtensions;
using Continuum.Streaming;

using Helpdesk.SharedKernel;
using Helpdesk.Tickets.Abstractions.TicketAggregate;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using Orleans.Streams;
using Orleans.Streams.Core;

namespace Helpdesk.Tickets.Automations.AssignOnCallAgent;

/// <summary>The Ticket Assigner of one ticket. It has no methods; the stream provider activates it.</summary>
public interface ITicketAssignerGrain : IGrainWithStringKey;

/// <summary>Assigns a ticket to the on-call support agent when it is opened.</summary>
/// <remarks>
///     An event can be delivered more than once, such as after a silo restarts before its checkpoint is saved. That is safe
///     here because a ticket is assigned only once: the second command fails and is skipped. An automation that does
///     something outside the event store, such as sending an email, must first check that it wasn't already done.
/// </remarks>
[GrainType("ticketAssigner")]
[ImplicitStreamSubscription(TicketReactors.TicketNamespace)]
public sealed partial class TicketAssignerGrain(IOptions<TicketAssignerOptions> options, ILogger<TicketAssignerGrain> logger)
    : Grain, ITicketAssignerGrain, IStreamSubscriptionObserver
{
    public const string AutomationName = "ticket-assigner";

    /// <summary>Attaches to the subscription the runtime created for the ticket's events.</summary>
    public async Task OnSubscribed(IStreamSubscriptionHandleFactory handleFactory)
        => await handleFactory.Create<IStreamedEvent<object>>().ResumeAsync((streamedEvent, _) => ReactAsync(streamedEvent.Event));

    private Task ReactAsync(object @event) => @event switch
    {
        TicketOpened opened => ReactToTicketOpenedAsync(opened),
        _ => Task.CompletedTask
    };

    /// <exception cref="TicketNotAssignedException">The ticket wasn't assigned for a reason that may pass, so the event is delivered again.</exception>
    private async Task ReactToTicketOpenedAsync(TicketOpened opened)
    {
        var ticketId = this.GetPrimaryKeyString();
        if (!string.Equals(opened.TicketId, ticketId, StringComparison.Ordinal))
        {
            LogEventForAnotherTicket(ticketId, opened.TicketId);
            return;
        }

        var assigned = await CurrentUser.RunAsAutomationAsync(AutomationName, () =>
            GrainFactory.GetGrain<ITicketGrain>(ticketId).AssignTicketAsync(new AssignTicketCommand(options.Value.OnCallAgent)));
        if (assigned.IsSuccess)
        {
            return;
        }

        if (AutomationErrors.IsRetryable(assigned.Error))
        {
            LogNotAssignedRetrying(ticketId, assigned.Error);
            throw new TicketNotAssignedException($"Ticket {ticketId} was not assigned and will be retried.");
        }
        LogNotAssignedSkipped(ticketId, assigned.Error);
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "The Ticket Assigner of ticket {TicketId} ignored an event for ticket {EventTicketId}.")]
    private partial void LogEventForAnotherTicket(string ticketId, string eventTicketId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Assigning ticket {TicketId} failed and will be retried: {Error}")]
    private partial void LogNotAssignedRetrying(string ticketId, Error error);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Ticket {TicketId} can't be assigned, such as because it already was, and is skipped: {Error}")]
    private partial void LogNotAssignedSkipped(string ticketId, Error error);
}

/// <summary>Thrown so the stream provider delivers the event again.</summary>
[GenerateSerializer]
public sealed class TicketNotAssignedException(string message) : Exception(message);
