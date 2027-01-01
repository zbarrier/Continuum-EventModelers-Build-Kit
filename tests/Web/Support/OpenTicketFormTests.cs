using Continuum.CSharpFunctionalExtensions;

using Helpdesk.Tickets.Abstractions;
using Helpdesk.Tickets.Abstractions.TicketAggregate;
using Helpdesk.Web.Components.Support;

using MudBlazor;

using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace Helpdesk.Web.Tests.Support;

public sealed class OpenTicketFormTests : WebTest
{
    private readonly ITicketGrain _ticket;
    private readonly List<string> _usedIds;
    private string? _openedId;

    public OpenTicketFormTests() => _ticket = AnyGrain<ITicketGrain>(out _usedIds);

    [Fact]
    public void Submit_SendsTheCommandAndReportsTheTicket()
    {
        _ticket.OpenTicketAsync(Arg.Any<OpenTicketCommand>()).Returns(Result.Success(new OpenTicketResponse([], 1)));
        var form = RenderForm();

        form.FindAll("input")[0].Change("Printer is on fire");
        form.FindAll("input")[1].Change("customer@example.com");
        form.Find("form").Submit();

        form.WaitForAssertion(() => Assert.Equal(Assert.Single(_usedIds), _openedId));
        _ticket.Received(1).OpenTicketAsync(new OpenTicketCommand("Printer is on fire", "customer@example.com", TicketPriority.Normal));
    }

    [Fact]
    public void ValidationError_IsShownOnItsField()
    {
        var error = TicketTitle.Create("", nameof(OpenTicketCommand.Title)).Error;
        _ticket.OpenTicketAsync(Arg.Any<OpenTicketCommand>()).Returns(Result.Failure<OpenTicketResponse>(error));
        var form = RenderForm();

        form.Find("form").Submit();

        form.WaitForAssertion(() => Assert.False(string.IsNullOrEmpty(FieldError(form, "Title"))));
        Assert.Null(FieldError(form, "Customer email"));
        Assert.Empty(form.FindComponents<MudAlert>());
        Assert.Null(_openedId);
    }

    [Fact]
    public void OtherError_IsShownAboveTheForm()
    {
        _ticket.OpenTicketAsync(Arg.Any<OpenTicketCommand>())
            .Returns(Result.Failure<OpenTicketResponse>(RequestErrors.NewAlreadyExists("The ticket was already opened.")));
        var form = RenderForm();

        form.Find("form").Submit();

        AssertShows(form, "The ticket was already opened.");
        Assert.Null(_openedId);
    }

    [Fact]
    public void TryingAgain_UsesTheSameTicketId()
    {
        _ticket.OpenTicketAsync(Arg.Any<OpenTicketCommand>()).ThrowsAsync(new TimeoutException());
        var form = RenderForm();

        form.Find("form").Submit();
        AssertShows(form, "This could not be saved.");
        form.Find("form").Submit();

        form.WaitForAssertion(() => Assert.Equal(2, _usedIds.Count));
        Assert.Equal(_usedIds[0], _usedIds[1]);
    }

    private IRenderedComponent<OpenTicketForm> RenderForm()
        => Render<OpenTicketForm>(parameters => parameters.Add(form => form.Opened, id => _openedId = id));
}
