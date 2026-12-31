using Continuum.Hosting;
using Continuum.Hosting.Orleans;
using Continuum.Orleans.Hosting;
using Continuum.Streaming.Orleans;
using Continuum.TypeMapping;

using Helpdesk.ReadModels.Postgres;
using Helpdesk.ReadModels.RavenDB;
using Helpdesk.SharedKernel;
using Helpdesk.SharedKernel.ReadModels;
using Helpdesk.Tickets.Abstractions.TicketAggregate;
using Helpdesk.Tickets.Automations;
using Helpdesk.Tickets.Automations.AssignOnCallAgent;
using Helpdesk.Tickets.Grains.ReadModels;
using Helpdesk.Tickets.Projections.Postgres;
using Helpdesk.Tickets.Projections.RavenDB;

using KurrentDB.Client;

using Orleans.Configuration;
using Orleans.Streams;

// The checkpoints of the projections' stream providers are kept with the projections, so both are kept or cleared together.
const string ProjectionCheckpoints = "checkpoints";
const string ProjectionCheckpointStorage = "SubscriptionCheckpointStore";

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.AddKeyedAzureTableServiceClient(HelpdeskStorage.ClusteringConnectionName);

builder.AddKeyedKurrentDBClient(HelpdeskStorage.KurrentDBConnectionName);
builder.Services.AddDefaultTypeMapAttributeMappers(HelpdeskStorage.KurrentDBConnectionName, TypeMapKinds.DomainEvent | TypeMapKinds.Metadata);
builder.AddTypeMappedJsonGrainStorageSerializer(HelpdeskStorage.KurrentDBConnectionName, requireStoredType: true);

builder.AddSubscriptionCheckpointStore<ulong>(ProjectionCheckpoints);
// An automation must not run again for old events, so its checkpoint is kept in KurrentDB, apart from the projections'.
builder.AddKurrentDBCheckpointStore(HelpdeskStorage.KurrentDBConnectionName);

var readModelStore = builder.Configuration.GetValue("ReadModels:Store", ReadModelStore.Postgres);
var readModels = builder.Configuration.GetConnectionString(HelpdeskStorage.ReadModelsConnectionName)
    ?? throw new InvalidOperationException($"The connection string '{HelpdeskStorage.ReadModelsConnectionName}' is missing. Start the app from the AppHost.");
if (readModelStore is ReadModelStore.RavenDB)
{
    builder.AddRavenDBClient(HelpdeskStorage.ReadModelsConnectionName);
    builder.Services.AddTicketsRavenDBReadModels();
}
else
{
    builder.Services.AddTicketsPostgresReadModels(readModels);
}

builder.Services.AddOptions<TicketAssignerOptions>()
    .BindConfiguration(TicketAssignerOptions.SectionName)
    .Validate(options => !string.IsNullOrWhiteSpace(options.OnCallAgent), $"Set {TicketAssignerOptions.SectionName}:{nameof(TicketAssignerOptions.OnCallAgent)}.")
    .ValidateOnStart();

builder.UseOrleans(silo =>
{
    silo.AddActivityPropagation();
    silo.AddKurrentDBBasedLogConsistencyProvider(HelpdeskStorage.EventLogProvider,
        options => options.ConnectionName = HelpdeskStorage.KurrentDBConnectionName);

    if (readModelStore is ReadModelStore.RavenDB)
    {
        silo.AddRavenDBGrainStorage(readModels, HelpdeskStorage.ProjectionsStorageName, ProjectionCheckpointStorage);
    }
    else
    {
        silo.AddPostgresGrainStorage(readModels, HelpdeskStorage.ProjectionsStorageName, ProjectionCheckpointStorage);
    }

    AddProjectionStreams(silo, TicketProjections.ProviderName, TicketStreams.Prefix);
    AddReactorStreams(silo, TicketReactors.ProviderName, TicketStreams.Prefix);
});

var app = builder.Build();

app.MapDefaultEndpoints();

await app.Services.InitializeReadModelStoresAsync();
await app.RunAsync();

// Delivers every event of the streams, from the first, to the projections that subscribe to the provider.
static void AddProjectionStreams(ISiloBuilder silo, string providerName, params string[] streamPrefixes)
    => AddStreams(silo, providerName, options =>
    {
        options.Filter = StreamFilter.Prefix(streamPrefixes);
        options.StartFromNow = false;
        options.CheckpointConnectionName = ProjectionCheckpoints;
    });

// Delivers the streams' events, from the first time the app runs, to the automations that subscribe to the provider.
static void AddReactorStreams(ISiloBuilder silo, string providerName, params string[] streamPrefixes)
    => AddStreams(silo, providerName, options =>
    {
        options.Filter = StreamFilter.Prefix(streamPrefixes);
        options.StartFromNow = true;
    });

static void AddStreams(ISiloBuilder silo, string providerName, Action<KurrentDBAllStreamCatchupSubscriptionReceiverOptions> configure)
    => silo.AddKurrentDBStreams(providerName, configurator =>
    {
        configurator.ConfigureKurrentDB(ob => ob.Configure(options => options.Name = providerName));
        configurator.Configure<KurrentDBDataAdapterOptions>(ob => ob.Configure(options => options.TypeMapperKey = HelpdeskStorage.KurrentDBConnectionName));
        configurator.UseAllStreamCatchupSubscription(ob => ob.Configure(configure));
        configurator.ConfigureStreamPubSub(StreamPubSubType.ImplicitOnly);
    });
