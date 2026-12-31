using Continuum.CSharpFunctionalExtensions;
using Continuum.Domain.Orleans;

using Helpdesk.SharedKernel;
using Helpdesk.Tickets.Abstractions;
using Helpdesk.Tickets.Abstractions.TicketAggregate;

namespace Helpdesk.Tickets.Grains.TicketAggregate;

public sealed partial class TicketGrain
{
    public async Task<Result<OpenTicketResponse>> OpenTicketAsync(OpenTicketCommand command)
    {
        return await Result.Success().BindTry(async () =>
        {
            return await Result.CombineForValidation(
                    TicketId.Create(this.GetPrimaryKeyString()).Deconstruct(out var ticketId),
                    UserId.Create(CurrentUser.InitiatedBy, nameof(TicketOpened.InitiatedBy)).Deconstruct(out var initiatedBy),
                    TicketTitle.Create(command.Title, nameof(OpenTicketCommand.Title)).Deconstruct(out var title),
                    EmailAddress.Create(command.CustomerEmail, nameof(OpenTicketCommand.CustomerEmail)).Deconstruct(out var customerEmail),
                    TicketPriority.Create(command.Priority, nameof(OpenTicketCommand.Priority)).Deconstruct(out var priority))
                .Ensure(() => State.StateMachine.CanFire(TicketCommand.OpenTicket),
                    () => RequestErrors.NewAlreadyExists("The ticket was already opened."))
                .BindWithStreamTransaction(this, transaction => transaction.Apply(new TicketOpened
                {
                    TicketId = ticketId!,
                    Title = title!,
                    CustomerEmail = customerEmail!,
                    Priority = priority!,
                    InitiatedBy = initiatedBy!,
                    OccurredAt = DateTimeOffset.UtcNow
                }))
                .Map(response => new OpenTicketResponse(response.Changes, response.Version));
        }, _grainCallErrorHandler);
    }
}

public sealed partial class TicketState
{
    private void Handle(TicketOpened evt) => Status = TicketStatus.Open;
}
