using Continuum.CSharpFunctionalExtensions;
using Continuum.Domain.Orleans;

using Helpdesk.SharedKernel;
using Helpdesk.Tickets.Abstractions;
using Helpdesk.Tickets.Abstractions.TicketAggregate;

namespace Helpdesk.Tickets.Grains.TicketAggregate;

public sealed partial class TicketGrain
{
    public async Task<Result<CloseTicketResponse>> CloseTicketAsync(CloseTicketCommand command)
    {
        return await Result.Success().BindTry(async () =>
        {
            return await Result.CombineForValidation(
                    TicketId.Create(this.GetPrimaryKeyString()).Deconstruct(out var ticketId),
                    UserId.Create(CurrentUser.InitiatedBy, nameof(TicketClosed.InitiatedBy)).Deconstruct(out var initiatedBy))
                .Ensure(() => State.Status != TicketStatus.None,
                    () => RequestErrors.NewNotFound("The ticket was not found."))
                .Ensure(() => State.StateMachine.CanFire(TicketCommand.CloseTicket),
                    () => RequestErrors.NewFailedPrecondition("The ticket is already closed."))
                .BindWithStreamTransaction(this, transaction => transaction.Apply(new TicketClosed
                {
                    TicketId = ticketId!,
                    InitiatedBy = initiatedBy!,
                    OccurredAt = DateTimeOffset.UtcNow
                }))
                .Map(response => new CloseTicketResponse(response.Changes, response.Version));
        }, _grainCallErrorHandler);
    }
}

public sealed partial class TicketState
{
    private void Handle(TicketClosed evt) => Status = TicketStatus.Closed;
}
