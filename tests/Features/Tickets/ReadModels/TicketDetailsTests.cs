using Continuum.CSharpFunctionalExtensions;
using Continuum.Streaming.Orleans.TestHarness;

using Helpdesk.Tickets.Abstractions.ReadModels;
using Helpdesk.Tickets.Grains.ReadModels;

using static Helpdesk.Tickets.Tests.TicketEvents;

namespace Helpdesk.Tickets.Tests.ReadModels;

public sealed class TicketDetailsTests(TicketsCluster fixture)
    : ProjectionGrainTestHarness<ITicketDetailsGrain, TicketDetailsGrain, TicketDetailsState>(fixture.Cluster, NewTicketId()),
      IClassFixture<TicketsCluster>
{
    private TicketDetails AfterOpened => new(GrainKey, "Printer on fire", "dana@example.com", "High", AssignedTo: null, At, ClosedAt: null);

    [Fact]
    public async Task Opened_ShowsTheTicket()
    {
        await Given(Opened(GrainKey));

        await When(() => Grain.GetDetailsAsync());

        Then<TicketDetails>(details => Assert.Equal(AfterOpened, details));
    }

    [Fact]
    public async Task Assigned_ShowsTheAgent()
    {
        await Given(Opened(GrainKey), Assigned(GrainKey));

        Then(state => Assert.Equal(AfterOpened with { AssignedTo = Agent }, state.Details));
    }

    [Fact]
    public async Task Closed_ShowsWhenTheTicketWasClosed()
    {
        await Given(Opened(GrainKey), Assigned(GrainKey), Closed(GrainKey));

        Then(state => Assert.Equal(AfterOpened with { AssignedTo = Agent, ClosedAt = At.AddHours(1) }, state.Details));
    }

    [Fact]
    public async Task NoEvents_IsNotFound()
    {
        await When(() => Grain.GetDetailsAsync());

        ThenError<RequestError>(error => Assert.Equal(ErrorCodes.NotFound, error.Code));
    }

    /// <summary>The harness calls the grain directly, so this checks that the grain is subscribed to the ticket's stream.</summary>
    [Fact]
    public async Task TicketStream_IsProjected()
    {
        await Cluster.PublishAsync(TicketProjections.ProviderName, TicketProjections.TicketNamespace, Opened(GrainKey));

        var details = await TicketStreamPublisher.WaitForAsync(async () =>
            (await Grain.GetDetailsAsync()) is { IsSuccess: true } result ? result.Value : null);

        Assert.Equal(AfterOpened, details);
    }
}
