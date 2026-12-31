using Continuum.CSharpFunctionalExtensions;

using Orleans.Concurrency;

namespace Helpdesk.Tickets.Abstractions.ReadModels;

/// <summary>Everything about one ticket, keyed by its <see cref="TicketId"/>. It follows the ticket's events with a short delay.</summary>
public interface ITicketDetailsGrain : IGrainWithStringKey
{
    [ReadOnly]
    Task<Result<TicketDetails>> GetDetailsAsync();
}

/// <param name="AssignedTo">The support agent, or <see langword="null"/> until the ticket is assigned.</param>
/// <param name="ClosedAt">When the ticket was closed, or <see langword="null"/> while it is open.</param>
[Alias("Tickets.TicketDetails.V1"), GenerateSerializer, Immutable]
public sealed record TicketDetails(
    string TicketId,
    string Title,
    string CustomerEmail,
    string Priority,
    string? AssignedTo,
    DateTimeOffset OpenedAt,
    DateTimeOffset? ClosedAt);
