using Continuum.CSharpFunctionalExtensions;
using Continuum.Domain.Orleans;

namespace Helpdesk.Tickets.Abstractions;

[Alias("Tickets.TicketTitle.V1"), GenerateSerializer, Immutable]
public sealed record TicketTitle : StringValueObject<TicketTitle>
{
    public const int MaxLength = 200;

    private TicketTitle(string value) : base(value) { }

    public static Result<TicketTitle> Create(string? value, string propertyName = nameof(TicketTitle))
        => Result.NotNullOrWhitespace(value, propertyName)
            .MaxLength(MaxLength, propertyName)
            .Map(title => new TicketTitle(title));
}
