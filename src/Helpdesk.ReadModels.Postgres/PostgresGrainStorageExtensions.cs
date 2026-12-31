using System.Data.Common;
using System.Reflection;

using Continuum.Serialization.Orleans;

using Helpdesk.SharedKernel.ReadModels;

using Microsoft.Extensions.DependencyInjection;

using Npgsql;

using Orleans.Hosting;

namespace Helpdesk.ReadModels.Postgres;

public static class PostgresGrainStorageExtensions
{
    private const string Invariant = "Npgsql";

    /// <summary>
    ///     Keeps grain state in Postgres under each of <paramref name="storageNames"/>, and registers the initializer that
    ///     creates Orleans' tables, which must run before the silo starts.
    /// </summary>
    public static ISiloBuilder AddPostgresGrainStorage(this ISiloBuilder silo, string connectionString, params IReadOnlyList<string> storageNames)
    {
        // Orleans finds the database driver by this name.
        DbProviderFactories.RegisterFactory(Invariant, NpgsqlFactory.Instance);

        // Orleans' default serializer writes .NET type names into the state, and then can't read back a list made with [..].
        var serializer = new TypeMappedJsonGrainStorageSerializer(TypeMappedJsonGrainStorageSerializer.DefaultOptions);

        foreach (var storageName in storageNames)
        {
            silo.AddAdoNetGrainStorage(storageName, options =>
            {
                options.Invariant = Invariant;
                options.ConnectionString = connectionString;
                options.GrainStorageSerializer = serializer;
            });
        }
        silo.Services.AddSingleton<IReadModelStoreInitializer>(new OrleansTablesInitializer(connectionString));
        return silo;
    }

    /// <summary>Runs Orleans' own scripts once. Orleans ships them as files to run by hand rather than running them itself.</summary>
    private sealed class OrleansTablesInitializer(string connectionString) : IReadModelStoreInitializer
    {
        // Any number that nothing else in the database locks.
        private const long LockId = 7_316_402_918;

        public async Task InitializeAsync(CancellationToken cancellationToken = default)
        {
            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync(cancellationToken);
            await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

            // Silos that start together take turns; the later ones then find the tables.
            await ExecuteAsync($"SELECT pg_advisory_xact_lock({LockId})");
            await using (var exists = new NpgsqlCommand("SELECT to_regclass('orleansquery') IS NOT NULL", connection, transaction))
            {
                if (await exists.ExecuteScalarAsync(cancellationToken) is true)
                {
                    return;
                }
            }

            var assembly = Assembly.GetExecutingAssembly();
            foreach (var script in assembly.GetManifestResourceNames().Where(name => name.EndsWith(".sql", StringComparison.Ordinal)).Order(StringComparer.Ordinal))
            {
                using var reader = new StreamReader(assembly.GetManifestResourceStream(script)!);
                await ExecuteAsync(await reader.ReadToEndAsync(cancellationToken));
            }
            await transaction.CommitAsync(cancellationToken);

            async Task ExecuteAsync(string sql)
            {
                await using var command = new NpgsqlCommand(sql, connection, transaction);
                await command.ExecuteNonQueryAsync(cancellationToken);
            }
        }
    }
}
