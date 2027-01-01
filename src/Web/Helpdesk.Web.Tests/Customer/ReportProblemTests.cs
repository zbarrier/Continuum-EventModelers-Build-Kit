using System.Net;

using Helpdesk.Web.Client.Customer;

using MudBlazor;

namespace Helpdesk.Web.Tests.Customer;

public sealed class ReportProblemTests : WebTest
{
    [Fact]
    public void Send_OpensTheTicket()
    {
        Api.Answer(HttpStatusCode.Created, new { TicketId = "42", Version = 1 });
        string? reportedId = null;
        var form = Render<ReportProblemForm>(parameters => parameters.Add(x => x.Reported, id => reportedId = id));

        form.Find("form").Submit();

        form.WaitForAssertion(() => Assert.Equal("42", reportedId));
        Assert.Equal(["POST /api/tickets"], Api.Requests);
    }

    [Fact]
    public void ValidationError_IsShownOnItsField()
    {
        Api.AnswerProblem(HttpStatusCode.UnprocessableEntity, """{ "errors": { "CustomerEmail": ["Not an email address."] } }""");
        var form = Render<ReportProblemForm>();

        form.Find("form").Submit();

        form.WaitForAssertion(() => Assert.Equal("Not an email address.", FieldError(form, "Customer email")));
        Assert.Empty(form.FindComponents<MudAlert>());
    }

    [Fact]
    public void OtherProblem_IsShownAboveTheForm()
    {
        Api.AnswerProblem(HttpStatusCode.Conflict, """{ "detail": "The ticket was already opened." }""");
        var form = Render<ReportProblemForm>();

        form.Find("form").Submit();

        AssertShows(form, "The ticket was already opened.");
    }

    [Fact]
    public void FailureOfTheServer_DoesNotShowItsDetails()
    {
        Api.AnswerProblem(HttpStatusCode.InternalServerError, """{ "detail": "Connection string is wrong." }""");
        var form = Render<ReportProblemForm>();

        form.Find("form").Submit();

        AssertShows(form, "This could not be saved.");
        Assert.DoesNotContain("Connection string", form.Markup, StringComparison.Ordinal);
    }

    [Fact]
    public void ReportedProblem_IsWaitedFor()
    {
        Api.Answer(HttpStatusCode.NotFound);
        Api.Answer(HttpStatusCode.OK, new { TicketId = "42", Title = "Printer is on fire", OpenedAt = DateTimeOffset.UnixEpoch });

        var ticket = Render<ReportedProblemSection>(parameters => parameters.Add(x => x.TicketId, "42"));

        AssertShows(ticket, "Printer is on fire");
        Assert.Equal(["GET /api/tickets/42", "GET /api/tickets/42"], Api.Requests);
    }

    [Fact]
    public void FailedRead_StillGivesTheTicketNumber()
    {
        Api.Answer(HttpStatusCode.InternalServerError);

        AssertShows(Render<ReportedProblemSection>(parameters => parameters.Add(x => x.TicketId, "42")), "Its number is 42.");
    }
}
