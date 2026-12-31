using Helpdesk.Tickets.Abstractions.TicketAggregate;
using Helpdesk.Tickets.Automations;
using Helpdesk.Tickets.Automations.AssignOnCallAgent;

using static Helpdesk.Tickets.Tests.TicketEvents;

namespace Helpdesk.Tickets.Tests.Automations;

/// <summary>Publishes events on the automation's stream and checks what the ticket recorded.</summary>
public sealed class TicketAssignerTests(TicketsCluster fixture) : IClassFixture<TicketsCluster>
{
    private readonly string _ticketId = NewTicketId();

    private ITicketGrain Ticket => fixture.Cluster.GrainFactory.GetGrain<ITicketGrain>(_ticketId);

    [Fact]
    public async Task TicketOpened_AssignsTheOnCallAgentAsTheAutomation()
    {
        await Ticket.LoadGivenEvents(Opened(_ticketId));

        await PublishAsync(Opened(_ticketId));

        var assigned = await WaitForAssignedAsync();
        Assert.Equal(TicketsCluster.OnCallAgent, assigned.AssignedTo);
        Assert.Equal("automation:" + TicketAssignerGrain.AutomationName, assigned.InitiatedBy);
    }

    /// <summary>
    ///     A ticket's events are delivered one after another, so this also checks that a delivery the ticket rejects doesn't
    ///     hold back the ones after it.
    /// </summary>
    [Fact]
    public async Task TicketOpened_DeliveredTwice_AssignsOnce()
    {
        await Ticket.LoadGivenEvents(Opened(_ticketId));

        await PublishAsync(Opened(_ticketId));
        await PublishAsync(Opened(_ticketId));
        await WaitForAssignedAsync();
        await Task.Delay(500, TestContext.Current.CancellationToken);

        Assert.Single((await Ticket.GetSavedEventsSince(0)).OfType<TicketAssigned>());
    }

    [Fact]
    public async Task TicketOpened_ForAnotherTicket_IsIgnored()
    {
        await Ticket.LoadGivenEvents(Opened(_ticketId));

        await fixture.Cluster.PublishAsync(TicketReactors.ProviderName, TicketReactors.TicketNamespace, _ticketId, Opened(NewTicketId()));
        await Task.Delay(500, TestContext.Current.CancellationToken);

        Assert.Empty((await Ticket.GetSavedEventsSince(0)).OfType<TicketAssigned>());
    }

    private Task PublishAsync(TicketEvent evt)
        => fixture.Cluster.PublishAsync(TicketReactors.ProviderName, TicketReactors.TicketNamespace, evt);

    private Task<TicketAssigned> WaitForAssignedAsync()
        => TicketStreamPublisher.WaitForAsync(async () =>
            (await Ticket.GetSavedEventsSince(0)).OfType<TicketAssigned>().FirstOrDefault());
}
