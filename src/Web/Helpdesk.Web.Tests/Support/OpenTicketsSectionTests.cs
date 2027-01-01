using Continuum.CSharpFunctionalExtensions;

using Helpdesk.Tickets.Abstractions;
using Helpdesk.Tickets.Abstractions.ReadModels;
using Helpdesk.Web.Components.Support;

using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace Helpdesk.Web.Tests.Support;

public sealed class OpenTicketsSectionTests : WebTest
{
    private readonly IOpenTicketsGrain _openTickets;

    public OpenTicketsSectionTests() => _openTickets = Grain<IOpenTicketsGrain>(IOpenTicketsGrain.Key);

    [Fact]
    public void Tickets_AreShownWithALinkToEach()
    {
        var ticketId = TicketId.Format(Guid.CreateVersion7());
        var ticket = new OpenTicket(ticketId, "Printer is on fire", TicketPriority.High, null, new DateTimeOffset(2027, 1, 2, 3, 4, 0, TimeSpan.Zero));
        _openTickets.GetTicketsAsync(0, 10).Returns(Result.Success(new OpenTicketsPage([ticket], 1)));

        var section = Render<OpenTicketsSection>();

        AssertShows(section, "Printer is on fire");
        AssertShows(section, "Open tickets (1)");
        AssertShows(section, "Nobody yet");
        AssertShows(section, "2027-01-02 03:04 UTC");
        Assert.NotNull(section.Find($"a[href='tickets/{ticketId}']"));
    }

    [Fact]
    public void NoTickets_SaysSo()
    {
        _openTickets.GetTicketsAsync(0, 10).Returns(Result.Success(new OpenTicketsPage([], 0)));

        AssertShows(Render<OpenTicketsSection>(), "No open tickets");
    }

    [Fact]
    public void FailedRead_IsNotShownAsAnEmptyList()
    {
        _openTickets.GetTicketsAsync(0, 10).ThrowsAsync(new TimeoutException());

        var section = Render<OpenTicketsSection>();

        AssertShows(section, "The open tickets could not be loaded.");
        Assert.DoesNotContain("No open tickets", section.Markup, StringComparison.Ordinal);
    }
}
