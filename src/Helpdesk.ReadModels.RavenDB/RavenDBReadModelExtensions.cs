using System.Reflection;

using Continuum.Streaming;

using Helpdesk.SharedKernel.ReadModels;

using Microsoft.Extensions.DependencyInjection;

using Raven.Client.Documents;
using Raven.Client.Documents.Indexes;

namespace Helpdesk.ReadModels.RavenDB;

public static class RavenDBReadModelExtensions
{
    /// <summary>
    ///     Registers a domain's read models: the checkpoint store named <paramref name="checkpointStoreName"/> for its
    ///     projections' subscriptions, and the initializer that creates the indexes in <paramref name="indexAssembly"/> when
    ///     the silo starts. The host registers the <see cref="IDocumentStore"/>.
    /// </summary>
    public static IServiceCollection AddRavenDBReadModels(this IServiceCollection services, Assembly indexAssembly, string checkpointStoreName)
        => services
            .AddKeyedSingleton<ICheckpointStore<ulong>>(checkpointStoreName,
                (provider, _) => new RavenDBCheckpointStore(provider.GetRequiredService<IDocumentStore>()))
            .AddSingleton<IReadModelStoreInitializer>(provider =>
                new IndexInitializer(provider.GetRequiredService<IDocumentStore>(), indexAssembly));

    private sealed class IndexInitializer(IDocumentStore store, Assembly indexAssembly) : IReadModelStoreInitializer
    {
        public Task InitializeAsync(CancellationToken cancellationToken = default)
            => IndexCreation.CreateIndexesAsync(indexAssembly, store, token: cancellationToken);
    }
}
