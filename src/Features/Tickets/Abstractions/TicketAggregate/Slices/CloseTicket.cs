using Continuum.CSharpFunctionalExtensions;
using Continuum.Domain;
using Continuum.Domain.Orleans;
using Continuum.TypeMapping;

namespace Helpdesk.Tickets.Abstractions.TicketAggregate;

public partial interface ITicketGrain
{
    /// <summary>Closes the ticket, whether or not it was assigned. A closed ticket can't change any more.</summary>
    Task<Result<CloseTicketResponse>> CloseTicketAsync(CloseTicketCommand command);
}

[Alias("Tickets.CloseTicketCommand.V1"), GenerateSerializer, Immutable]
public sealed record CloseTicketCommand;

[Alias("Tickets.CloseTicketResponse.V1"), GenerateSerializer, Immutable]
public sealed class CloseTicketResponse(IReadOnlyList<IChange> changes, int version) : CommandResponseWithChangesBase(changes, version);

/// <summary>The ticket needs no more work.</summary>
[Alias("Tickets.TicketClosed.V1"), DomainEventType("Tickets.TicketClosed.V1"), GenerateSerializer, Immutable]
public sealed class TicketClosed : TicketEvent;
