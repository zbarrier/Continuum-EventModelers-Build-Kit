namespace Helpdesk.Tickets.Projections;

/// <summary>The names the domain's list projections share with their subscriptions.</summary>
public static class TicketReadModels
{
    /// <summary>
    ///     The checkpoint store the projections' subscriptions use, which reads the checkpoints the projections save with
    ///     their batches.
    /// </summary>
    public const string CheckpointStoreName = "tickets-readmodels";
}
