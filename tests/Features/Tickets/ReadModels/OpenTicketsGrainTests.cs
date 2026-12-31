using Continuum.CSharpFunctionalExtensions;

using Helpdesk.Tickets.Abstractions.ReadModels;

namespace Helpdesk.Tickets.Tests.ReadModels;

/// <summary>What the query grain adds to its reader. <see cref="OpenTicketsProjectionTests"/> covers the lists themselves.</summary>
public sealed class OpenTicketsGrainTests(TicketsCluster fixture) : IClassFixture<TicketsCluster>
{
    private IOpenTicketsGrain OpenTickets => fixture.Cluster.GrainFactory.GetGrain<IOpenTicketsGrain>(IOpenTicketsGrain.Key);

    [Fact]
    public async Task GetTickets_ReturnsTheReadersPage()
    {
        var result = await OpenTickets.GetTicketsAsync(skip: 20, take: 2);

        Assert.True(result.IsSuccess);
        Assert.Equal(["20", "21"], result.Value.Tickets.Select(ticket => ticket.TicketId));
        Assert.Equal(1000, result.Value.TotalCount);
    }

    [Theory]
    [InlineData(-1, 10)]
    [InlineData(0, 0)]
    [InlineData(0, OpenTicketsPage.MaxSize + 1)]
    public async Task GetTickets_RejectsAnInvalidPage(int skip, int take)
    {
        var result = await OpenTickets.GetTicketsAsync(skip, take);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorCodes.InvalidArgument, Assert.IsType<RequestError>(result.Error).Code);
    }
}
