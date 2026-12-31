using Continuum.CSharpFunctionalExtensions;
using Continuum.Domain.Orleans;

namespace Helpdesk.SharedKernel;

[Alias("SharedKernel.EmailAddress.V1"), GenerateSerializer, Immutable]
public sealed record EmailAddress : StringValueObject<EmailAddress>
{
    private EmailAddress(string value) : base(value) { }

    public static Result<EmailAddress> Create(string? value, string propertyName = nameof(EmailAddress))
        => Result.NotNullOrWhitespace(value, propertyName)
            .IsEmail(propertyName)
            .Map(email => new EmailAddress(email));
}
