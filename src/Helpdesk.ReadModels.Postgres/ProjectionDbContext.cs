using Microsoft.EntityFrameworkCore;

namespace Helpdesk.ReadModels.Postgres;

/// <summary>
///     One domain's read models in Postgres, in a schema of their own, with the checkpoints of the subscriptions that project
///     them, so a batch's rows and its checkpoint are saved in one transaction.
/// </summary>
public abstract class ProjectionDbContext(DbContextOptions options, string schema) : DbContext(options)
{
    public DbSet<ProjectionCheckpoint> ProjectionCheckpoints => Set<ProjectionCheckpoint>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(schema);

        var checkpoint = modelBuilder.Entity<ProjectionCheckpoint>();
        checkpoint.HasKey(entity => entity.Key);
        // A save fails when another writer has moved the checkpoint since it was read.
        checkpoint.Property(entity => entity.Position).IsConcurrencyToken();
    }
}

/// <summary>How far a projection's subscription has processed.</summary>
public sealed class ProjectionCheckpoint
{
    /// <summary>The checkpoint's key, <c>{sourceConnectionName}/{subscriptionName}/{partitionId}</c>.</summary>
    public required string Key { get; init; }

    /// <summary>The position the subscription has processed up to.</summary>
    public ulong Position { get; set; }
}
