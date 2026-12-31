namespace Helpdesk.Tickets.Automations.AssignOnCallAgent;

/// <summary>The Ticket Assigner's settings, from the <c>TicketAssigner</c> section of the Silo's configuration.</summary>
public sealed class TicketAssignerOptions
{
    public const string SectionName = "TicketAssigner";

    /// <summary>The user ID of the support agent new tickets are assigned to.</summary>
    public string OnCallAgent { get; set; } = "";
}
