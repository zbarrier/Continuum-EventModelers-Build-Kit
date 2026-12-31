using Helpdesk.ReadModels.Postgres;
using Helpdesk.Tickets.Projections.Postgres.OpenTickets;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Helpdesk.Tickets.Projections.Postgres;

/// <summary>The domain's read models, in the <c>tickets</c> schema.</summary>
/// <remarks>
///     After you change a row type, add a migration; the silo applies it when it starts:
///     <c>dotnet ef migrations add {Name} --project src/Features/Tickets/Projections.Postgres</c>
/// </remarks>
public sealed class TicketsReadModelsContext(DbContextOptions<TicketsReadModelsContext> options)
    : ProjectionDbContext(options, Schema)
{
    public const string Schema = "tickets";

    public DbSet<OpenTicketRow> OpenTickets => Set<OpenTicketRow>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        var openTicket = modelBuilder.Entity<OpenTicketRow>();
        openTicket.HasKey(row => row.TicketId);
        openTicket.HasIndex(row => new { row.OpenedAt, row.TicketId });
    }
}

/// <summary>Creates the context for <c>dotnet ef</c>, which writes a migration without connecting to a database.</summary>
internal sealed class TicketsReadModelsContextFactory : IDesignTimeDbContextFactory<TicketsReadModelsContext>
{
    public TicketsReadModelsContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<TicketsReadModelsContext>();
        options.UseReadModelsPostgres(connectionString: null, TicketsReadModelsContext.Schema);
        return new TicketsReadModelsContext(options.Options);
    }
}
