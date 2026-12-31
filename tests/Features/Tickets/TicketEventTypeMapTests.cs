using System.Runtime.CompilerServices;

using Continuum.TypeMapping;

using Helpdesk.Tickets.Abstractions.TicketAggregate;

namespace Helpdesk.Tickets.Tests;

/// <summary>Events are stored under these names, so an existing name must never change. Add a line for every new event.</summary>
public sealed class TicketEventTypeMapTests
{
    [Theory]
    [InlineData(typeof(TicketOpened), "Tickets.TicketOpened.V1")]
    [InlineData(typeof(TicketAssigned), "Tickets.TicketAssigned.V1")]
    [InlineData(typeof(TicketClosed), "Tickets.TicketClosed.V1")]
    public void Event_IsStoredUnderItsName(Type eventType, string typeIdentifier)
    {
        RuntimeHelpers.RunModuleConstructor(eventType.Module.ModuleHandle);

        var registration = Assert.Single(
            TypeMapRegistry.GetRegistrations(TypeMapKinds.DomainEvent),
            item => item.Type == eventType);

        Assert.Equal(typeIdentifier, registration.TypeIdentifier);
    }
}
