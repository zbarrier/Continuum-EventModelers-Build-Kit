using Continuum.CSharpFunctionalExtensions;
using Continuum.Domain.Orleans;
using Continuum.Domain.Orleans.TestHarness;

using Helpdesk.SharedKernel;
using Helpdesk.Tickets.Abstractions.TicketAggregate;
using Helpdesk.Tickets.Grains.TicketAggregate;

using static Helpdesk.Tickets.Tests.TicketEvents;

namespace Helpdesk.Tickets.Tests.TicketAggregate;

public sealed class OpenTicketTests(TicketsCluster fixture)
    : EventDrivenStateMachineGrainTestHarness<ITicketGrain, TicketGrain, TicketState, TicketEvent, TicketStatus, TicketCommand>(
        fixture.Cluster, NewTicketId()),
      IClassFixture<TicketsCluster>
{
    private static readonly OpenTicketCommand Command = new("Printer on fire", "dana@example.com", "High");

    private ITicketGrain Ticket => Cluster.GrainFactory.GetGrain<ITicketGrain>(GrainId);

    [Fact]
    public async Task OpenTicket_RecordsTheTicket()
    {
        var before = DateTimeOffset.UtcNow;

        await When(() => Ticket.OpenTicketAsync(Command));

        Then<OpenTicketResponse>(response =>
        {
            Assert.Equal(1, response.Version);
            var opened = Assert.IsType<TicketOpened>(Assert.IsType<Change>(Assert.Single(response.Changes)).Event);
            Assert.InRange(opened.OccurredAt, before, DateTimeOffset.UtcNow);
            Assert.Equivalent(new
            {
                TicketId = GrainId,
                Title = "Printer on fire",
                CustomerEmail = "dana@example.com",
                Priority = "High",
                InitiatedBy = CurrentUser.Anonymous,
                opened.OccurredAt
            }, opened);
        });
    }

    [Fact]
    public async Task OpenTicket_RejectsATicketThatIsAlreadyOpen()
    {
        await Given(Opened(GrainId));

        await When(() => Ticket.OpenTicketAsync(Command));

        ThenError<RequestError>(error => Assert.Equal(ErrorCodes.AlreadyExists, error.Code));
    }

    [Fact]
    public async Task OpenTicket_ReportsEveryInvalidValue()
    {
        await When(() => Ticket.OpenTicketAsync(new OpenTicketCommand(" ", "not-an-email", "Urgent")));

        ThenError<ValidationError>(error => Assert.Equal(
            [nameof(OpenTicketCommand.Title), nameof(OpenTicketCommand.CustomerEmail), nameof(OpenTicketCommand.Priority)],
            error.Entries.Select(entry => entry.Target)));
    }
}
