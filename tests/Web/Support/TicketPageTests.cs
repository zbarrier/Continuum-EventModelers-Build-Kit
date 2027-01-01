using Continuum.CSharpFunctionalExtensions;

using Helpdesk.Tickets.Abstractions;
using Helpdesk.Tickets.Abstractions.ReadModels;
using Helpdesk.Tickets.Abstractions.TicketAggregate;
using Helpdesk.Web.Components.Support;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace Helpdesk.Web.Tests.Support;

public sealed class TicketPageTests : WebTest
{
    private static readonly Guid Id = Guid.CreateVersion7();
    private static readonly string Key = TicketId.Format(Id);
    private static readonly TicketDetails Open = new(
        Key, "Printer is on fire", "customer@example.com", TicketPriority.High, "agent-on-call", DateTimeOffset.UnixEpoch, null);
    private static readonly Result<TicketDetails> NotFound
        = Result.Failure<TicketDetails>(RequestErrors.NewNotFound("The ticket was not found."));

    private readonly ITicketDetailsGrain _details;

    public TicketPageTests() => _details = Grain<ITicketDetailsGrain>(Key);

    [Fact]
    public void OpenTicket_IsShownAndCanBeClosed()
    {
        var closed = Open with { ClosedAt = DateTimeOffset.UnixEpoch.AddDays(1) };
        // The first read after the command is still the old one.
        _details.GetDetailsAsync().Returns(Result.Success(Open), Result.Success(Open), Result.Success(closed));
        Grain<ITicketGrain>(Key).CloseTicketAsync(new CloseTicketCommand()).Returns(Result.Success(new CloseTicketResponse([], 3)));
        var page = RenderPage();
        AssertShows(page, "Printer is on fire");

        page.Find("button").Click();

        AssertShows(page, "1970-01-02 00:00 UTC");
        Assert.Empty(page.FindAll("button"));
    }

    [Fact]
    public void UnknownTicket_SaysSoAtOnce()
    {
        _details.GetDetailsAsync().Returns(NotFound);

        AssertShows(RenderPage(), "There is no ticket with this ID.");
        _details.Received(1).GetDetailsAsync();
    }

    [Fact]
    public void TicketThatWasJustOpened_IsWaitedFor()
    {
        _details.GetDetailsAsync().Returns(NotFound, Result.Success(Open));
        Services.GetRequiredService<NavigationManager>().NavigateTo(TicketPage.Url(Key, justOpened: true));

        AssertShows(RenderPage(), "Printer is on fire");
    }

    [Fact]
    public void FailedRead_IsNotShownAsAnUnknownTicket()
    {
        _details.GetDetailsAsync().ThrowsAsync(new TimeoutException());

        var page = RenderPage();

        AssertShows(page, "The ticket could not be loaded.");
        Assert.DoesNotContain("There is no ticket", page.Markup, StringComparison.Ordinal);
    }

    private IRenderedComponent<TicketPage> RenderPage() => Render<TicketPage>(parameters => parameters.Add(page => page.Id, Id));
}
