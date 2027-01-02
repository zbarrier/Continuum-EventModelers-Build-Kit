using Continuum.CSharpFunctionalExtensions;
using Continuum.Domain.Orleans;

namespace Helpdesk.Tickets.Abstractions;

/// <summary>How urgent a ticket is. It is text rather than an enum, so the stored events stay readable.</summary>
[Alias("Tickets.TicketPriority.V1"), GenerateSerializer, Immutable]
public sealed record TicketPriority : StringValueObject<TicketPriority>
{
    public const string Low = "Low";
    public const string Normal = "Normal";
    public const string High = "High";

    private TicketPriority(string value) : base(value) { }

    public static Result<TicketPriority> Create(string? value, string propertyName = nameof(TicketPriority))
        => Result.NotNullOrWhitespace(value, propertyName)
            .Ensure(priority => priority is Low or Normal or High,
                () => new ValidationError(propertyName, "Tickets.UnknownPriority", "'{0}' must be Low, Normal or High.", propertyName))
            .Map(priority => new TicketPriority(priority));
}
