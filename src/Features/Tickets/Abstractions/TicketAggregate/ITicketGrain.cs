using Continuum.Domain;
using Continuum.Domain.Orleans;

namespace Helpdesk.Tickets.Abstractions.TicketAggregate;

/// <summary>One support ticket, keyed by its <see cref="TicketId"/>. Each slice adds its command in its own file.</summary>
public partial interface ITicketGrain : IEventDrivenStateMachineGrain;

/// <summary>What every ticket event has, so a projection can find the ticket of any of them.</summary>
[GenerateSerializer, Immutable]
public abstract class TicketEvent : DomainEvent
{
    [Id(0)] public required string TicketId { get; init; }
}
