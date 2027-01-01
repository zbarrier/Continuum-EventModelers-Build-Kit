using System.Net;
using System.Net.Http.Json;
using System.Text;

namespace Helpdesk.Web.Tests;

/// <summary>Answers each request with the next response.</summary>
public sealed class FakeApi : HttpMessageHandler
{
    private readonly Queue<HttpResponseMessage> _responses = [];

    /// <summary>The requests so far, such as <c>GET /api/tickets</c>.</summary>
    public List<string> Requests { get; } = [];

    public void Answer(HttpStatusCode status) => _responses.Enqueue(new HttpResponseMessage(status));

    public void Answer(HttpStatusCode status, object body)
        => _responses.Enqueue(new HttpResponseMessage(status) { Content = JsonContent.Create(body) });

    /// <summary>Answers with a problem details response, as the API does for an error.</summary>
    public void AnswerProblem(HttpStatusCode status, string json)
        => _responses.Enqueue(new HttpResponseMessage(status) { Content = new StringContent(json, Encoding.UTF8, "application/problem+json") });

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Requests.Add($"{request.Method} {request.RequestUri!.AbsolutePath}");
        return Task.FromResult(_responses.Dequeue());
    }
}
