using Continuum.Hosting;
using Continuum.Hosting.Orleans;
using Continuum.Orleans.Hosting;
using Continuum.Streaming.Orleans.KurrentDB.SelfHostedSubscriptions;
using Continuum.Streaming.Orleans.KurrentDB.SelfHostedSubscriptions.Configuration;
using Continuum.Streaming.Orleans.KurrentDB.SelfHostedSubscriptions.Diagnostics;
using Continuum.TypeMapping;

using Helpdesk.SharedKernel;
using Helpdesk.SharedKernel.ReadModels;
using Helpdesk.Subscriptions.Worker.Tickets;
using Helpdesk.Tickets.Projections;
using Helpdesk.Tickets.Projections.Postgres;
using Helpdesk.Tickets.Projections.RavenDB;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

builder.AddKeyedKurrentDBClient(HelpdeskStorage.KurrentDBConnectionName);
builder.Services.AddDefaultTypeMapAttributeMappers(HelpdeskStorage.KurrentDBConnectionName, TypeMapKinds.DomainEvent | TypeMapKinds.Metadata);
builder.AddTypeMappedJsonGrainStorageSerializer(HelpdeskStorage.KurrentDBConnectionName, requireStoredType: true);

builder.Services.AddHealthChecks().AddKurrentDBCatchupSubscriptions();
builder.Services.AddOpenTelemetry()
    .WithMetrics(metrics => metrics.AddMeter(KurrentDBCatchupSubscriptionMetrics.MeterName))
    .WithTracing(tracing => tracing.AddSource(KurrentDBCatchupSubscriptionTracing.ActivitySourceName));

// The silo creates the tables or indexes.
if (builder.Configuration.GetValue("ReadModels:Store", ReadModelStore.Postgres) is ReadModelStore.RavenDB)
{
    builder.AddRavenDBClient(HelpdeskStorage.ReadModelsConnectionName);
    builder.Services.AddTicketsRavenDBReadModels();
}
else
{
    builder.Services.AddTicketsPostgresReadModels(
        builder.Configuration.GetConnectionString(HelpdeskStorage.ReadModelsConnectionName)
        ?? throw new InvalidOperationException($"The connection string '{HelpdeskStorage.ReadModelsConnectionName}' is missing. Start the app from the AppHost."));
}

// Also turn each subscription on in appsettings.json.
AddSubscription(OpenTicketsProjectionSubscription.Info, TicketReadModels.CheckpointStoreName);

var app = builder.Build();

app.MapDefaultEndpoints();

app.Run();

void AddSubscription(KurrentDBAllStreamCatchupSubscriptionInfo subscriptionInfo, string checkpointStoreName)
{
    builder.Services.Configure<KurrentDBCatchupSubscriptionOptions>(subscriptionInfo.Name, options =>
    {
        options.TypeMapperKey = HelpdeskStorage.KurrentDBConnectionName;
        options.CheckpointConnectionName = checkpointStoreName;
    });
    builder.AddKurrentDBAllStreamCatchupSubscription(subscriptionInfo);
}
