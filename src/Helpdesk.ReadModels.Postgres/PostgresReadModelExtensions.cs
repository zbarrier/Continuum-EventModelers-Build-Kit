using Continuum.Streaming;

using Helpdesk.SharedKernel.ReadModels;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Helpdesk.ReadModels.Postgres;

public static class PostgresReadModelExtensions
{
    /// <summary>
    ///     Registers a domain's read models: its context, the checkpoint store named <paramref name="checkpointStoreName"/>
    ///     for its projections' subscriptions, and the initializer that applies its migrations when the silo starts.
    /// </summary>
    public static IServiceCollection AddPostgresReadModels<TContext>(this IServiceCollection services,
        string connectionString, string schema, string checkpointStoreName)
        where TContext : ProjectionDbContext
        => services
            .AddPooledDbContextFactory<TContext>(options => options.UseReadModelsPostgres(connectionString, schema))
            .AddKeyedSingleton<ICheckpointStore<ulong>>(checkpointStoreName,
                (provider, _) => new PostgresCheckpointStore<TContext>(provider.GetRequiredService<IDbContextFactory<TContext>>()))
            .AddSingleton<IReadModelStoreInitializer, MigrationInitializer<TContext>>();

    /// <summary>
    ///     Configures a read model context: snake_case names, and its migration history in its own schema, so each domain's
    ///     migrations are apart. The design-time factory <c>dotnet ef</c> uses must call it too.
    /// </summary>
    public static DbContextOptionsBuilder UseReadModelsPostgres(this DbContextOptionsBuilder options, string? connectionString, string schema)
        => options
            .UseNpgsql(connectionString, npgsql => npgsql.MigrationsHistoryTable("__ef_migrations_history", schema))
            .UseSnakeCaseNamingConvention();

    private sealed class MigrationInitializer<TContext>(IDbContextFactory<TContext> contextFactory) : IReadModelStoreInitializer
        where TContext : ProjectionDbContext
    {
        /// <remarks>EF Core locks the database while it migrates, so silos that start together don't migrate twice.</remarks>
        public async Task InitializeAsync(CancellationToken cancellationToken = default)
        {
            await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
            await context.Database.MigrateAsync(cancellationToken);
        }
    }
}
