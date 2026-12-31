using Continuum.CSharpFunctionalExtensions;
using Continuum.CSharpFunctionalExtensions.Orleans;

using Helpdesk.Tickets.Abstractions.ReadModels;
using Helpdesk.Tickets.Projections;

using Microsoft.Extensions.Logging;

using Orleans.Concurrency;

namespace Helpdesk.Tickets.Grains.ReadModels;

/// <summary>Reads the open tickets from the read model store, which the Subscriptions Worker's projection keeps.</summary>
[StatelessWorker]
[GrainType("openTickets")]
public sealed class OpenTicketsGrain(IOpenTicketsReader reader, ILogger<OpenTicketsGrain> logger) : Grain, IOpenTicketsGrain
{
    public async Task<Result<OpenTicketsPage>> GetTicketsAsync(int skip, int take)
    {
        return await Result.Success()
            .Ensure(() => skip >= 0 && take is >= 1 and <= OpenTicketsPage.MaxSize,
                () => RequestErrors.NewInvalidArg("Skip must not be negative and take must be from 1 to {0}.", OpenTicketsPage.MaxSize))
            .BindTry(async () => Result.Success(await reader.GetPageAsync(skip, take)),
                ex => GlobalGrainErrorHandler.Default(ex, logger));
    }
}
