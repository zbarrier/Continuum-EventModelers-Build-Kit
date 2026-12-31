using Continuum.CSharpFunctionalExtensions;
using Continuum.Domain;
using Continuum.Domain.Orleans;
using Continuum.TypeMapping;

namespace Helpdesk.Tickets.Abstractions.TicketAggregate;

public partial interface ITicketGrain
{
    /// <summary>Opens the ticket. A ticket is opened only once.</summary>
    Task<Result<OpenTicketResponse>> OpenTicketAsync(OpenTicketCommand command);
}

[Alias("Tickets.OpenTicketCommand.V1"), GenerateSerializer, Immutable]
public sealed record OpenTicketCommand(string Title, string CustomerEmail, string Priority);

[Alias("Tickets.OpenTicketResponse.V1"), GenerateSerializer, Immutable]
public sealed class OpenTicketResponse(IReadOnlyList<IChange> changes, int version) : CommandResponseWithChangesBase(changes, version);

/// <summary>A customer's problem was recorded as a ticket.</summary>
[Alias("Tickets.TicketOpened.V1"), DomainEventType("Tickets.TicketOpened.V1"), GenerateSerializer, Immutable]
public sealed class TicketOpened : TicketEvent
{
    [Id(0)] public required string Title { get; init; }
    [Id(1)] public required string CustomerEmail { get; init; }
    [Id(2)] public required string Priority { get; init; }
}
