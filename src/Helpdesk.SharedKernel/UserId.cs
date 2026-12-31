using Continuum.CSharpFunctionalExtensions;
using Continuum.Domain.Orleans;

namespace Helpdesk.SharedKernel;

/// <summary>The ID of a user, or of the automation that acts as one.</summary>
[Alias("SharedKernel.UserId.V1"), GenerateSerializer, Immutable]
public sealed record UserId : StringValueObject<UserId>
{
    public const int MaxLength = 200;

    private UserId(string value) : base(value) { }

    public static Result<UserId> Create(string? value, string propertyName = nameof(UserId))
        => Result.NotNullOrWhitespace(value, propertyName)
            .MaxLength(MaxLength, propertyName)
            .Map(userId => new UserId(userId));
}
