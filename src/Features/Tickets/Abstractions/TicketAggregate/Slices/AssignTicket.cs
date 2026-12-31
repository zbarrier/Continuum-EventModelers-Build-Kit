using Continuum.CSharpFunctionalExtensions;
using Continuum.Domain;
using Continuum.Domain.Orleans;
using Continuum.TypeMapping;

namespace Helpdesk.Tickets.Abstractions.TicketAggregate;

public partial interface ITicketGrain
{
    /// <summary>Assigns the open ticket to a support agent. A ticket is assigned only once.</summary>
    Task<Result<AssignTicketResponse>> AssignTicketAsync(AssignTicketCommand command);
}

[Alias("Tickets.AssignTicketCommand.V1"), GenerateSerializer, Immutable]
public sealed record AssignTicketCommand(string AssignedTo);

[Alias("Tickets.AssignTicketResponse.V1"), GenerateSerializer, Immutable]
public sealed class AssignTicketResponse(IReadOnlyList<IChange> changes, int version) : CommandResponseWithChangesBase(changes, version);

/// <summary>The ticket was given to a support agent.</summary>
[Alias("Tickets.TicketAssigned.V1"), DomainEventType("Tickets.TicketAssigned.V1"), GenerateSerializer, Immutable]
public sealed class TicketAssigned : TicketEvent
{
    [Id(0)] public required string AssignedTo { get; init; }
}
