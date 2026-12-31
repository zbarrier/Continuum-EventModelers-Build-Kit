using Continuum.Streaming;

using Helpdesk.SharedKernel.ReadModels;
using Helpdesk.Tickets.Abstractions.ReadModels;
using Helpdesk.Tickets.Abstractions.TicketAggregate;
using Helpdesk.Tickets.Projections;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using static Helpdesk.Tickets.Tests.TicketEvents;

namespace Helpdesk.Tickets.Tests.ReadModels;

public sealed class PostgresOpenTicketsProjectionTests() : OpenTicketsProjectionTests(ReadModelStore.Postgres);

public sealed class RavenDBOpenTicketsProjectionTests() : OpenTicketsProjectionTests(ReadModelStore.RavenDB);

/// <summary>
///     The same tests for both stores, each on a new database: what the open tickets list shows, and how a batch is saved
///     with its checkpoint.
/// </summary>
public abstract class OpenTicketsProjectionTests(ReadModelStore storeType) : IAsyncLifetime
{
    private static readonly CheckpointKey Subscription = new("kurrentdb", "OpenTicketsProjection", "0");

    private ReadModelDatabase _database = null!;
    private ulong _position;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private IOpenTicketsProjection Projection => _database.Services.GetRequiredService<IOpenTicketsProjection>();

    private ICheckpointStore<ulong> Checkpoints
        => _database.Services.GetRequiredKeyedService<ICheckpointStore<ulong>>(TicketReadModels.CheckpointStoreName);

    public async ValueTask InitializeAsync() => _database = await ReadModelDatabase.CreateAsync(storeType);

    public ValueTask DisposeAsync() => _database.DisposeAsync();

    [Fact]
    public async Task Opened_ListsTheTicket()
    {
        var ticketId = NewTicketId();

        await ProjectAsync(Opened(ticketId));

        Assert.Equal([new OpenTicket(ticketId, "Printer on fire", "High", AssignedTo: null, At)], (await GetPageAsync()).Tickets);
    }

    [Fact]
    public async Task Assigned_ShowsTheAgent()
    {
        var ticketId = NewTicketId();
        await ProjectAsync(Opened(ticketId));

        await ProjectAsync(Assigned(ticketId));

        Assert.Equal(Agent, Assert.Single((await GetPageAsync()).Tickets).AssignedTo);
    }

    [Fact]
    public async Task Closed_RemovesTheTicket()
    {
        var (closed, open) = (NewTicketId(), NewTicketId());
        await ProjectAsync(Opened(closed), Opened(open));

        await ProjectAsync(Closed(closed));

        Assert.Equal(open, Assert.Single((await GetPageAsync()).Tickets).TicketId);
    }

    [Fact]
    public async Task OpenedAssignedAndClosedInOneBatch_ListsNothing()
    {
        var ticketId = NewTicketId();

        await ProjectAsync(Opened(ticketId), Assigned(ticketId), Closed(ticketId));

        Assert.Empty((await GetPageAsync()).Tickets);
        Assert.Equal(_position, await Checkpoints.GetLastCheckpointAsync(Subscription, Ct));
    }

    [Fact]
    public async Task GetPage_ReturnsTheOldestFirstWithTheTotal()
    {
        // Sorted, since IDs created in the same millisecond aren't in order.
        string[] ticketIds = [.. new[] { NewTicketId(), NewTicketId(), NewTicketId() }.Order(StringComparer.Ordinal)];
        await ProjectAsync(
            Opened(ticketIds[2], at: At.AddMinutes(2)),
            // Opened at the same moment as the first in another time zone, so the ID decides.
            Opened(ticketIds[1], at: At.ToOffset(TimeSpan.FromHours(5))),
            Opened(ticketIds[0], at: At));

        var firstPage = await GetPageAsync(0, 2);
        var lastPage = await GetPageAsync(2, 2);

        Assert.Equal(ticketIds[..2], firstPage.Tickets.Select(ticket => ticket.TicketId));
        Assert.Equal(ticketIds[2..], lastPage.Tickets.Select(ticket => ticket.TicketId));
        Assert.Equal((3, 3), (firstPage.TotalCount, lastPage.TotalCount));
    }

    [Fact]
    public async Task Project_SkipsTheEventsAtOrBeforeTheCheckpoint()
    {
        var ticketId = NewTicketId();
        await Projection.ProjectAsync(Subscription, [new ProjectedEvent(10, Opened(ticketId)), new ProjectedEvent(12, Assigned(ticketId))], Ct);

        await Projection.ProjectAsync(Subscription,
            [new ProjectedEvent(10, Opened(ticketId)), new ProjectedEvent(12, Assigned(ticketId, "someone-else"))], Ct);

        Assert.Equal(Agent, Assert.Single((await GetPageAsync()).Tickets).AssignedTo);
        Assert.Equal(12UL, await Checkpoints.GetLastCheckpointAsync(Subscription, Ct));
    }

    [Fact]
    public async Task Project_ByTwoWritersAtOnce_AppliesTheBatchOnce()
    {
        var ticketId = NewTicketId();
        ProjectedEvent[] batch = [new(10, Opened(ticketId)), new(11, Assigned(ticketId))];

        await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => ProjectWithRetryAsync()));

        Assert.Equal(ticketId, Assert.Single((await GetPageAsync()).Tickets).TicketId);
        Assert.Equal(11UL, await Checkpoints.GetLastCheckpointAsync(Subscription, Ct));

        // The subscription retries a batch for as long as its error is transient.
        async Task ProjectWithRetryAsync()
        {
            while (true)
            {
                try
                {
                    await Projection.ProjectAsync(Subscription, batch, Ct);
                    return;
                }
                catch (Exception exception) when (Projection.IsTransient(exception))
                {
                }
            }
        }
    }

    [Fact]
    public async Task Checkpoint_IsNullBeforeAnythingIsSaved()
        => Assert.Null(await Checkpoints.GetLastCheckpointAsync(Subscription, Ct));

    [Fact]
    public async Task Checkpoint_OnlyMovesForward()
    {
        await Checkpoints.StoreCheckpointAsync(Subscription, 20, Ct);
        await Checkpoints.StoreCheckpointAsync(Subscription, 15, Ct);

        Assert.Equal(20UL, await Checkpoints.GetLastCheckpointAsync(Subscription, Ct));
    }

    [Fact]
    public async Task Checkpoint_HoldsEveryPosition()
    {
        await Checkpoints.StoreCheckpointAsync(Subscription, ulong.MaxValue, Ct);

        Assert.Equal(ulong.MaxValue, await Checkpoints.GetLastCheckpointAsync(Subscription, Ct));
    }

    [Fact]
    public async Task IsTransient_IsFalseForAnErrorThatRetryingWontFix()
    {
        Assert.False(Projection.IsTransient(new InvalidOperationException()));
        if (storeType is ReadModelStore.Postgres)
        {
            // A null in a required column fails every time.
            var exception = await Assert.ThrowsAsync<DbUpdateException>(() => ProjectAsync(Opened(NewTicketId(), title: null!)));
            Assert.False(Projection.IsTransient(exception));
        }
    }

    private Task ProjectAsync(params TicketEvent[] events)
        => Projection.ProjectAsync(Subscription, [.. events.Select(evt => new ProjectedEvent(++_position, evt))], Ct);

    private async Task<OpenTicketsPage> GetPageAsync(int skip = 0, int take = OpenTicketsPage.MaxSize)
    {
        await _database.WaitForIndexesAsync();
        return await _database.Services.GetRequiredService<IOpenTicketsReader>().GetPageAsync(skip, take, Ct);
    }
}
