using Helpdesk.SharedKernel.ReadModels;
using Helpdesk.Tickets.Abstractions.ReadModels;

namespace Helpdesk.Tickets.Projections;

/// <summary>Reads the open tickets. The silo's query grain uses it.</summary>
public interface IOpenTicketsReader
{
    /// <summary>A page of the open tickets by when they were opened, then by ID.</summary>
    Task<OpenTicketsPage> GetPageAsync(int skip, int take, CancellationToken cancellationToken = default);
}

/// <summary>Keeps the open tickets. The Subscriptions Worker's subscription runs it.</summary>
public interface IOpenTicketsProjection : IEventProjection;
