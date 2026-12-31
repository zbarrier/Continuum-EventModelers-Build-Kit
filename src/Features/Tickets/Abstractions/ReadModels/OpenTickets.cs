using Continuum.CSharpFunctionalExtensions;

using Orleans.Concurrency;

namespace Helpdesk.Tickets.Abstractions.ReadModels;

/// <summary>The tickets that are not closed, oldest first. It follows the tickets' events with a short delay.</summary>
public interface IOpenTicketsGrain : IGrainWithStringKey
{
    /// <summary>The key of the grain. It keeps no state, so every caller uses the same one.</summary>
    public const string Key = "default";

    /// <param name="skip">How many tickets to skip.</param>
    /// <param name="take">The most tickets to return, from 1 to <see cref="OpenTicketsPage.MaxSize"/>.</param>
    [ReadOnly]
    Task<Result<OpenTicketsPage>> GetTicketsAsync(int skip, int take);
}

/// <param name="Tickets">The page's tickets.</param>
/// <param name="TotalCount">How many tickets are open in all.</param>
[Alias("Tickets.OpenTicketsPage.V1"), GenerateSerializer, Immutable]
public sealed record OpenTicketsPage(IReadOnlyList<OpenTicket> Tickets, int TotalCount)
{
    public const int MaxSize = 100;
}

/// <param name="AssignedTo">The support agent, or <see langword="null"/> until the ticket is assigned.</param>
[Alias("Tickets.OpenTicket.V1"), GenerateSerializer, Immutable]
public sealed record OpenTicket(
    string TicketId,
    string Title,
    string Priority,
    string? AssignedTo,
    DateTimeOffset OpenedAt);
