using Continuum.Hosting;
using Continuum.TypeMapping;

using Helpdesk.SharedKernel;
using Helpdesk.Tickets.Abstractions.ReadModels;
using Helpdesk.Tickets.Automations;
using Helpdesk.Tickets.Automations.AssignOnCallAgent;
using Helpdesk.Tickets.Grains.ReadModels;
using Helpdesk.Tickets.Projections;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using Orleans.Configuration;
using Orleans.Serialization;
using Orleans.Storage;
using Orleans.Streams;
using Orleans.TestingHost;

namespace Helpdesk.Tickets.Tests;

/// <summary>
///     A silo with the domain's grains, all in memory. Use it as a class fixture. Memory streams stand in for the KurrentDB
///     stream providers, so a test publishes the events they would deliver (see <see cref="TicketStreamPublisher"/>).
/// </summary>
public sealed class TicketsCluster : IAsyncLifetime
{
    public const string OnCallAgent = "agent-on-call";

    public TestCluster Cluster { get; } = new TestClusterBuilder(1)
        .AddSiloBuilderConfigurator<SiloConfigurator>()
        .AddClientBuilderConfigurator<ClientConfigurator>()
        .Build();

    public async ValueTask InitializeAsync() => await Cluster.DeployAsync();

    public async ValueTask DisposeAsync() => await Cluster.StopAllSilosAsync();

    private sealed class SiloConfigurator : ISiloConfigurator
    {
        public void Configure(ISiloBuilder silo)
        {
            silo.AddMemoryGrainStorageAsDefault();
            silo.AddLogStorageBasedLogConsistencyProvider(HelpdeskStorage.EventLogProvider);
            silo.Services.AddDefaultTypeMapAttributeMappers(HelpdeskStorage.KurrentDBConnectionName, TypeMapKinds.DomainEvent);

            silo.AddMemoryStreams(TicketProjections.ProviderName, streams => streams.ConfigureStreamPubSub(StreamPubSubType.ImplicitOnly));
            silo.AddMemoryStreams(TicketReactors.ProviderName, streams => streams.ConfigureStreamPubSub(StreamPubSubType.ImplicitOnly));
            silo.AddMemoryGrainStorage(HelpdeskStorage.ProjectionsStorageName);
            silo.Services.AddOptions<MemoryGrainStorageOptions>(HelpdeskStorage.ProjectionsStorageName)
                .PostConfigure<Serializer>((options, serializer) => options.GrainStorageSerializer = new OrleansGrainStorageSerializer(serializer));

            silo.Services.Configure<TicketAssignerOptions>(options => options.OnCallAgent = OnCallAgent);
            silo.Services.AddSingleton<IOpenTicketsReader, StubOpenTicketsReader>();
        }
    }

    private sealed class ClientConfigurator : IClientBuilderConfigurator
    {
        public void Configure(IConfiguration configuration, IClientBuilder client)
            => client
                .AddMemoryStreams(TicketProjections.ProviderName)
                .AddMemoryStreams(TicketReactors.ProviderName);
    }

    /// <summary>Returns the ticket numbers <c>skip</c> to <c>skip + take</c>. The real readers are tested on their databases.</summary>
    private sealed class StubOpenTicketsReader : IOpenTicketsReader
    {
        public Task<OpenTicketsPage> GetPageAsync(int skip, int take, CancellationToken cancellationToken = default)
            => Task.FromResult(new OpenTicketsPage(
                [.. Enumerable.Range(skip, take).Select(number => new OpenTicket($"{number}", "Printer on fire", "High", null, TicketEvents.At))],
                TotalCount: 1000));
    }
}
