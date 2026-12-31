using Continuum.CSharpFunctionalExtensions;
using Continuum.Domain.Orleans;
using Continuum.Domain.Orleans.TestHarness;

using Helpdesk.SharedKernel;
using Helpdesk.Tickets.Abstractions.TicketAggregate;
using Helpdesk.Tickets.Grains.TicketAggregate;

using static Helpdesk.Tickets.Tests.TicketEvents;

namespace Helpdesk.Tickets.Tests.TicketAggregate;

public sealed class CloseTicketTests(TicketsCluster fixture)
    : EventDrivenStateMachineGrainTestHarness<ITicketGrain, TicketGrain, TicketState, TicketEvent, TicketStatus, TicketCommand>(
        fixture.Cluster, NewTicketId()),
      IClassFixture<TicketsCluster>
{
    private ITicketGrain Ticket => Cluster.GrainFactory.GetGrain<ITicketGrain>(GrainId);

    [Fact]
    public async Task CloseTicket_ClosesAnAssignedTicket()
    {
        var before = DateTimeOffset.UtcNow;
        await Given(Opened(GrainId), Assigned(GrainId));

        await When(() => Ticket.CloseTicketAsync(new CloseTicketCommand()));

        Then<CloseTicketResponse>(response =>
        {
            Assert.Equal(3, response.Version);
            var closed = Assert.IsType<TicketClosed>(Assert.IsType<Change>(Assert.Single(response.Changes)).Event);
            Assert.InRange(closed.OccurredAt, before, DateTimeOffset.UtcNow);
            Assert.Equivalent(new
            {
                TicketId = GrainId,
                InitiatedBy = CurrentUser.Anonymous,
                closed.OccurredAt
            }, closed);
        });
    }

    [Fact]
    public async Task CloseTicket_ClosesATicketThatWasNeverAssigned()
    {
        await Given(Opened(GrainId));

        await When(() => Ticket.CloseTicketAsync(new CloseTicketCommand()));

        Then<CloseTicketResponse>(response => Assert.Single(response.Changes));
    }

    [Fact]
    public async Task CloseTicket_RejectsATicketThatWasNotOpened()
    {
        await When(() => Ticket.CloseTicketAsync(new CloseTicketCommand()));

        ThenError<RequestError>(error => Assert.Equal(ErrorCodes.NotFound, error.Code));
    }

    [Fact]
    public async Task CloseTicket_RejectsATicketThatIsAlreadyClosed()
    {
        await Given(Opened(GrainId), Closed(GrainId));

        await When(() => Ticket.CloseTicketAsync(new CloseTicketCommand()));

        ThenError<RequestError>(error => Assert.Equal(ErrorCodes.FailedPrecondition, error.Code));
    }
}
