using System.Data.Common;

using Orleans.Hosting;
using Orleans.Providers.RavenDb.StorageProviders;

using Raven.Client.Documents.Conventions;

namespace Helpdesk.ReadModels.RavenDB;

public static class RavenDBGrainStorageExtensions
{
    private const string StateSuffix = "State";

    /// <summary>Keeps grain state in RavenDB under each of <paramref name="storageNames"/>.</summary>
    /// <remarks>
    ///     A document's ID is its grain's ID, such as <c>ticketDetails/{ticketId}</c>, and its collection is its state type
    ///     without <c>State</c>, such as <c>TicketDetails</c>. The ID leaves out the state's name, so a grain must not keep
    ///     more than one state in the same storage.
    /// </remarks>
    public static ISiloBuilder AddRavenDBGrainStorage(this ISiloBuilder silo, string connectionString, params IReadOnlyList<string> storageNames)
    {
        var settings = new DbConnectionStringBuilder { ConnectionString = connectionString };
        foreach (var storageName in storageNames)
        {
            silo.AddRavenDbGrainStorage(storageName, options =>
            {
                options.Urls = [(string)settings["URL"]];
                options.DatabaseName = (string)settings["Database"];
                options.KeyGenerator = (_, grainId) => grainId.ToString();
                options.Conventions = new DocumentConventions { FindCollectionName = CollectionName };
            });
        }
        return silo;
    }

    private static string CollectionName(Type type)
    {
        var name = type.Name.Split('`')[0];
        return name.Length > StateSuffix.Length && name.EndsWith(StateSuffix, StringComparison.Ordinal)
            ? name[..^StateSuffix.Length]
            : DocumentConventions.DefaultGetCollectionName(type);
    }
}
