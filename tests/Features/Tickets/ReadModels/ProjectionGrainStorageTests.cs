using System.Net;
using System.Net.Sockets;

using Continuum.Streaming.Orleans;

using Helpdesk.ReadModels.Postgres;
using Helpdesk.ReadModels.RavenDB;
using Helpdesk.SharedKernel;
using Helpdesk.SharedKernel.ReadModels;
using Helpdesk.Tickets.Abstractions.ReadModels;
using Helpdesk.Tickets.Grains.ReadModels;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

using Orleans.Runtime;
using Orleans.Storage;

using static Helpdesk.Tickets.Tests.TicketEvents;

namespace Helpdesk.Tickets.Tests.ReadModels;

/// <summary>Checks that a silo keeps a per-key projection's state in the database, including creating Orleans' Postgres tables.</summary>
public sealed class ProjectionGrainStorageTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData(ReadModelStore.Postgres)]
    [InlineData(ReadModelStore.RavenDB)]
    public async Task TicketDetails_AreStillThereAfterTheSiloRestarts(ReadModelStore storeType)
    {
        await using var database = await ReadModelDatabase.CreateAsync(storeType);
        var details = new TicketDetails(NewTicketId(), "Printer on fire", "dana@example.com", "High", Agent, At, ClosedAt: null);
        var grainId = GrainId.Create("ticketDetails", details.TicketId);
        // How far the projection has read, which keeps it from applying an event twice.
        var watermark = new ProjectionWatermark("kurrentdb", "$all", "0", "42", SubSequenceNumber: 0);

        using (var silo = await StartSiloAsync(storeType, database.ConnectionString))
        {
            var state = new TicketDetailsState { Details = details };
            state.Watermarks.Entries = [watermark];
            await StorageOf(silo).WriteStateAsync("ticketDetails", grainId, new GrainState<TicketDetailsState>(state));
            await silo.StopAsync(Ct);
        }

        using (var silo = await StartSiloAsync(storeType, database.ConnectionString))
        {
            var read = new GrainState<TicketDetailsState>(new TicketDetailsState());
            await StorageOf(silo).ReadStateAsync("ticketDetails", grainId, read);

            Assert.True(read.RecordExists);
            Assert.NotNull(read.State);
            Assert.Equal(details, read.State.Details);
            Assert.Equal([watermark], read.State.Watermarks.Entries);
            await silo.StopAsync(Ct);
        }
    }

    // The compiler gives [..] a type of its own when the property is an interface, which the stored state must not depend on.
    [Theory]
    [InlineData(ReadModelStore.Postgres)]
    [InlineData(ReadModelStore.RavenDB)]
    public async Task State_WithAListFromACollectionExpression_CanBeReadBack(ReadModelStore storeType)
    {
        await using var database = await ReadModelDatabase.CreateAsync(storeType);
        var grainId = GrainId.Create("ticketHistory", NewTicketId());
        string[] names = ["opened", "closed"];

        using var silo = await StartSiloAsync(storeType, database.ConnectionString);
        await StorageOf(silo).WriteStateAsync("ticketHistory", grainId,
            new GrainState<TicketHistoryState>(new TicketHistoryState { Entries = [.. names.Select(name => new TicketHistoryEntry(name, At))] }));
        var read = new GrainState<TicketHistoryState>(new TicketHistoryState());
        await StorageOf(silo).ReadStateAsync("ticketHistory", grainId, read);

        Assert.Equal([new("opened", At), new("closed", At)], read.State?.Entries);
        await silo.StopAsync(Ct);
    }

    public sealed record TicketHistoryEntry(string Name, DateTimeOffset At);

    public sealed class TicketHistoryState
    {
        public IReadOnlyList<TicketHistoryEntry> Entries { get; set; } = [];
    }

    private static IGrainStorage StorageOf(IHost silo)
        => silo.Services.GetRequiredKeyedService<IGrainStorage>(HelpdeskStorage.ProjectionsStorageName);

    private static async Task<IHost> StartSiloAsync(ReadModelStore storeType, string connectionString)
    {
        var builder = Host.CreateApplicationBuilder();
        builder.UseOrleans(silo =>
        {
            silo.UseLocalhostClustering(FreePort(), FreePort());
            if (storeType is ReadModelStore.Postgres)
            {
                silo.AddPostgresGrainStorage(connectionString, HelpdeskStorage.ProjectionsStorageName);
            }
            else
            {
                silo.AddRavenDBGrainStorage(connectionString, HelpdeskStorage.ProjectionsStorageName);
            }
        });
        var host = builder.Build();
        await host.Services.InitializeReadModelStoresAsync(Ct);
        await host.StartAsync(Ct);
        return host;
    }

    private static int FreePort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }
}
