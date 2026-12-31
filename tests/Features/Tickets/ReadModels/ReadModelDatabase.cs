using Helpdesk.SharedKernel.ReadModels;
using Helpdesk.Tickets.Projections.Postgres;
using Helpdesk.Tickets.Projections.RavenDB;

using Microsoft.Extensions.DependencyInjection;

using Npgsql;

using Raven.Client.Documents;
using Raven.Client.Documents.Operations.Indexes;
using Raven.Client.ServerWide;
using Raven.Client.ServerWide.Operations;

using Testcontainers.PostgreSql;
using Testcontainers.RavenDb;

namespace Helpdesk.Tickets.Tests.ReadModels;

/// <summary>
///     A new, empty read model database, with the services the hosts register for it. Its server runs in a container that the
///     first test starts and the whole run shares; Testcontainers removes it afterwards.
/// </summary>
public sealed class ReadModelDatabase : IAsyncDisposable
{
    // The images the AppHost runs.
    private const string PostgresImage = "postgres:18.4";
    private const string RavenDBImage = "ravendb/ravendb:7.2-latest";

    private static readonly Lazy<Task<string>> PostgresServer = new(async () =>
    {
        var container = new PostgreSqlBuilder(PostgresImage).Build();
        await container.StartAsync();
        return container.GetConnectionString();
    });

    private static readonly Lazy<Task<string>> RavenDBServer = new(async () =>
    {
        var container = new RavenDbBuilder(RavenDBImage).Build();
        await container.StartAsync();
        return container.GetConnectionString();
    });

    private ReadModelDatabase(ServiceProvider services, string connectionString)
    {
        Services = services;
        ConnectionString = connectionString;
    }

    public ServiceProvider Services { get; }

    /// <summary>The connection string, as the AppHost would pass it to the hosts.</summary>
    public string ConnectionString { get; }

    public static async Task<ReadModelDatabase> CreateAsync(ReadModelStore storeType)
    {
        var name = $"test_{Guid.NewGuid():N}";
        var database = storeType switch
        {
            ReadModelStore.Postgres => await CreatePostgresAsync(name),
            ReadModelStore.RavenDB => await CreateRavenDBAsync(name),
            _ => throw new ArgumentOutOfRangeException(nameof(storeType), storeType, null)
        };
        await database.Services.InitializeReadModelStoresAsync();
        return database;
    }

    /// <summary>Waits until RavenDB's indexes include every saved document. Postgres is always up to date.</summary>
    public async Task WaitForIndexesAsync()
    {
        if (Services.GetService<IDocumentStore>() is not { } store)
        {
            return;
        }

        using var session = store.OpenAsyncSession();
        foreach (var indexName in await store.Maintenance.SendAsync(new GetIndexNamesOperation(0, int.MaxValue)))
        {
            await session.Advanced.AsyncDocumentQuery<object>(indexName)
                .WaitForNonStaleResults(TimeSpan.FromSeconds(30))
                .Take(0)
                .ToListAsync();
        }
    }

    public ValueTask DisposeAsync() => Services.DisposeAsync();

    private static async Task<ReadModelDatabase> CreatePostgresAsync(string name)
    {
        var server = await PostgresServer.Value;
        await using (var connection = new NpgsqlConnection(server))
        {
            await connection.OpenAsync();
            await using var command = new NpgsqlCommand($"CREATE DATABASE {name}", connection);
            await command.ExecuteNonQueryAsync();
        }

        var connectionString = new NpgsqlConnectionStringBuilder(server) { Database = name, MaxPoolSize = 5 }.ConnectionString;
        return new ReadModelDatabase(
            new ServiceCollection().AddTicketsPostgresReadModels(connectionString).BuildServiceProvider(),
            connectionString);
    }

    private static async Task<ReadModelDatabase> CreateRavenDBAsync(string name)
    {
        var server = await RavenDBServer.Value;
        var store = new DocumentStore { Urls = [server], Database = name }.Initialize();
        await store.Maintenance.Server.SendAsync(new CreateDatabaseOperation(new DatabaseRecord(name)));
        return new ReadModelDatabase(
            new ServiceCollection().AddSingleton(_ => store).AddTicketsRavenDBReadModels().BuildServiceProvider(),
            $"URL={server};Database={name}");
    }
}
