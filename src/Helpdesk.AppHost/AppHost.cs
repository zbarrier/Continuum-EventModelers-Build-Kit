var builder = DistributedApplication.CreateBuilder(args);

// The data volumes keep the events and read models when the AppHost restarts.
var clustering = builder.AddAzureStorage("storage")
    .RunAsEmulator(azurite => azurite.WithDataVolume())
    .AddTables("clustering");

// The KurrentDB version Continuum is tested with. Browse the events at http://localhost:2113.
var kurrentdb = builder.AddKurrentDB("kurrentdb", port: 2113)
    .WithImageTag("26.2.3")
    .WithEndpoint("http", endpoint => endpoint.IsProxied = false)
    .WithDataVolume();

// The read models' database, Postgres or RavenDB, set by ReadModels:Store in appsettings.json. Only the chosen one starts.
// After switching, the new database is filled from the events. The automations don't run again.
var readModelStore = builder.Configuration["ReadModels:Store"] ?? "Postgres";
IResourceBuilder<IResourceWithConnectionString> readModels = readModelStore switch
{
    // The tests use the same version (ReadModelDatabase.cs).
    "Postgres" => builder.AddPostgres("postgres")
        .WithImageTag("18.4")
        .WithDataVolume()
        .AddDatabase("readmodels"),
    // Browse the documents at http://localhost:18080.
    "RavenDB" => builder.AddRavenDB("ravendb")
        .WithEndpoint("http", endpoint => endpoint.Port = 18080)
        .WithDataVolume()
        .AddDatabase("readmodels", databaseName: "readmodels", ensureCreated: true),
    _ => throw new InvalidOperationException($"ReadModels:Store is '{readModelStore}'; set it to Postgres or RavenDB.")
};

// A new cluster ID on each run, so a silo doesn't wait for the previous run's silos. The service ID must stay the same,
// since the stored checkpoints are keyed by it.
var orleans = builder.AddOrleans("helpdesk")
    .WithServiceId("helpdesk")
    .WithClusterId($"helpdesk-{Guid.NewGuid():N}")
    .WithClustering(clustering)
    .WithMemoryGrainStorage("Default");

var silo = builder.AddProject<Projects.Helpdesk_Silo>("silo")
    .WithReference(orleans)
    .WithReference(kurrentdb)
    .WithReference(readModels)
    .WithEnvironment("ReadModels__Store", readModelStore)
    .WaitFor(clustering)
    .WaitFor(kurrentdb)
    .WaitFor(readModels);

// Exactly one instance: each instance of a subscription would handle every event.
builder.AddProject<Projects.Helpdesk_Subscriptions_Worker>("subscriptions-worker")
    .WithReplicas(1)
    .WithReference(kurrentdb)
    .WithReference(readModels)
    .WithEnvironment("ReadModels__Store", readModelStore)
    .WaitFor(silo);

var api = builder.AddProject<Projects.Helpdesk_API>("api")
    .WithExternalHttpEndpoints()
    .WithReference(orleans.AsClient())
    .WaitFor(silo);

// The pages that run on the server call the grains, and those that run in the browser call the API through this app.
builder.AddProject<Projects.Helpdesk_Web>("web")
    .WithExternalHttpEndpoints()
    .WithReference(orleans.AsClient())
    .WithReference(api)
    .WaitFor(silo)
    .WaitFor(api);

builder.Build().Run();
