using Continuum.CSharpFunctionalExtensions;
using Continuum.Domain.Orleans;

namespace Helpdesk.Tickets.Abstractions;

/// <summary>A ticket's ID, which is the key of its grain: a GUID as lowercase text with hyphens.</summary>
[Alias("Tickets.TicketId.V1"), GenerateSerializer, Immutable]
public sealed record TicketId : StringValueObject<TicketId>
{
    private TicketId(string value) : base(value) { }

    public static Result<TicketId> Create(string? value, string propertyName = nameof(TicketId))
        => Result.IsGuidAndNotEmpty(value, propertyName)
            .Map(ticketId => new TicketId(Format(ticketId)));

    /// <summary>The grain key of the ticket with this ID. One ticket must never have two keys, so always build the key here.</summary>
    public static string Format(Guid ticketId) => ticketId.ToString("D");
}
