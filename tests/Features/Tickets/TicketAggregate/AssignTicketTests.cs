using Continuum.CSharpFunctionalExtensions;
using Continuum.Domain.Orleans;
using Continuum.Domain.Orleans.TestHarness;

using Helpdesk.SharedKernel;
using Helpdesk.Tickets.Abstractions.TicketAggregate;
using Helpdesk.Tickets.Grains.TicketAggregate;

using static Helpdesk.Tickets.Tests.TicketEvents;

namespace Helpdesk.Tickets.Tests.TicketAggregate;

public sealed class AssignTicketTests(TicketsCluster fixture)
    : EventDrivenStateMachineGrainTestHarness<ITicketGrain, TicketGrain, TicketState, TicketEvent, TicketStatus, TicketCommand>(
        fixture.Cluster, NewTicketId()),
      IClassFixture<TicketsCluster>
{
    private static readonly AssignTicketCommand Command = new(Agent);

    private ITicketGrain Ticket => Cluster.GrainFactory.GetGrain<ITicketGrain>(GrainId);

    [Fact]
    public async Task AssignTicket_RecordsTheAgent()
    {
        var before = DateTimeOffset.UtcNow;
        await Given(Opened(GrainId));

        await When(() => Ticket.AssignTicketAsync(Command));

        Then<AssignTicketResponse>(response =>
        {
            Assert.Equal(2, response.Version);
            var assigned = Assert.IsType<TicketAssigned>(Assert.IsType<Change>(Assert.Single(response.Changes)).Event);
            Assert.InRange(assigned.OccurredAt, before, DateTimeOffset.UtcNow);
            Assert.Equivalent(new
            {
                TicketId = GrainId,
                AssignedTo = Agent,
                InitiatedBy = CurrentUser.Anonymous,
                assigned.OccurredAt
            }, assigned);
        });
    }

    [Fact]
    public async Task AssignTicket_RejectsATicketThatWasNotOpened()
    {
        await When(() => Ticket.AssignTicketAsync(Command));

        ThenError<RequestError>(error => Assert.Equal(ErrorCodes.NotFound, error.Code));
    }

    [Fact]
    public async Task AssignTicket_RejectsATicketThatIsAlreadyAssigned()
    {
        await Given(Opened(GrainId), Assigned(GrainId));

        await When(() => Ticket.AssignTicketAsync(Command));

        ThenError<RequestError>(error => Assert.Equal(ErrorCodes.FailedPrecondition, error.Code));
    }

    [Fact]
    public async Task AssignTicket_RejectsAClosedTicket()
    {
        await Given(Opened(GrainId), Closed(GrainId));

        await When(() => Ticket.AssignTicketAsync(Command));

        ThenError<RequestError>(error => Assert.Equal(ErrorCodes.FailedPrecondition, error.Code));
    }

    [Fact]
    public async Task AssignTicket_RejectsAMissingAgent()
    {
        await Given(Opened(GrainId));

        await When(() => Ticket.AssignTicketAsync(new AssignTicketCommand("")));

        ThenError<ValidationError>(error => Assert.Equal(nameof(AssignTicketCommand.AssignedTo), Assert.Single(error.Entries).Target));
    }
}
