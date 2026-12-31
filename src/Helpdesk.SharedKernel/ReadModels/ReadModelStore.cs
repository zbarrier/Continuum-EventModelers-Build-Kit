using Microsoft.Extensions.DependencyInjection;

namespace Helpdesk.SharedKernel.ReadModels;

/// <summary>The database the read models are kept in, set by <c>ReadModels:Store</c>. The AppHost passes its own setting to the hosts.</summary>
public enum ReadModelStore
{
    Postgres,
    RavenDB
}

/// <summary>Prepares a read model store, such as by creating its tables or indexes.</summary>
public interface IReadModelStoreInitializer
{
    Task InitializeAsync(CancellationToken cancellationToken = default);
}

public static class ReadModelStoreExtensions
{
    /// <summary>
    ///     Runs every <see cref="IReadModelStoreInitializer"/>. The Silo calls it before it starts, since Orleans reads its
    ///     Postgres tables while starting.
    /// </summary>
    public static async Task InitializeReadModelStoresAsync(this IServiceProvider services, CancellationToken cancellationToken = default)
    {
        foreach (var initializer in services.GetServices<IReadModelStoreInitializer>())
        {
            await initializer.InitializeAsync(cancellationToken);
        }
    }
}
