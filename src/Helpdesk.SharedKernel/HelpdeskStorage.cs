namespace Helpdesk.SharedKernel;

/// <summary>The connection and provider names the hosts, grains and tests share. The AppHost's resources have the same names.</summary>
public static class HelpdeskStorage
{
    /// <summary>The KurrentDB database that holds every event, and the key of its type mapper.</summary>
    public const string KurrentDBConnectionName = "kurrentdb";

    /// <summary>The database that holds the read models, which is Postgres or RavenDB (see <see cref="ReadModelStore"/>).</summary>
    public const string ReadModelsConnectionName = "readmodels";

    /// <summary>The Azure Table storage Orleans keeps its cluster membership in.</summary>
    public const string ClusteringConnectionName = "clustering";

    /// <summary>The log-consistency provider that saves the event-sourced grains' events.</summary>
    public const string EventLogProvider = "EventLog";

    /// <summary>The grain storage that holds the state of the per-key projections.</summary>
    public const string ProjectionsStorageName = "Projections";
}
