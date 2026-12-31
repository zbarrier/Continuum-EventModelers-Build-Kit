using Continuum.CSharpFunctionalExtensions;
using Continuum.Domain.Orleans;

using Helpdesk.SharedKernel;
using Helpdesk.Tickets.Abstractions;
using Helpdesk.Tickets.Abstractions.TicketAggregate;

namespace Helpdesk.Tickets.Grains.TicketAggregate;

public sealed partial class TicketGrain
{
    public async Task<Result<AssignTicketResponse>> AssignTicketAsync(AssignTicketCommand command)
    {
        return await Result.Success().BindTry(async () =>
        {
            return await Result.CombineForValidation(
                    TicketId.Create(this.GetPrimaryKeyString()).Deconstruct(out var ticketId),
                    UserId.Create(CurrentUser.InitiatedBy, nameof(TicketAssigned.InitiatedBy)).Deconstruct(out var initiatedBy),
                    UserId.Create(command.AssignedTo, nameof(AssignTicketCommand.AssignedTo)).Deconstruct(out var assignedTo))
                .Ensure(() => State.Status != TicketStatus.None,
                    () => RequestErrors.NewNotFound("The ticket was not found."))
                .Ensure(() => State.StateMachine.CanFire(TicketCommand.AssignTicket),
                    () => State.Status == TicketStatus.Closed
                        ? RequestErrors.NewFailedPrecondition("The ticket is closed.")
                        : RequestErrors.NewFailedPrecondition("The ticket is already assigned."))
                .BindWithStreamTransaction(this, transaction => transaction.Apply(new TicketAssigned
                {
                    TicketId = ticketId!,
                    AssignedTo = assignedTo!,
                    InitiatedBy = initiatedBy!,
                    OccurredAt = DateTimeOffset.UtcNow
                }))
                .Map(response => new AssignTicketResponse(response.Changes, response.Version));
        }, _grainCallErrorHandler);
    }
}

public sealed partial class TicketState
{
    private void Handle(TicketAssigned evt) => Status = TicketStatus.Assigned;
}
