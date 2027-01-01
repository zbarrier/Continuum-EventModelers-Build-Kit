using System.Net.Http.Json;
using System.Text.Json;

using Microsoft.Extensions.Logging;

namespace Helpdesk.Web.Client.Shared;

/// <summary>The state of a form that posts to the API. A validation error is shown on its field, any other above the form.</summary>
/// <param name="logger">Logs a request that fails.</param>
/// <param name="fieldLabels">The label of each field, by the request's property name.</param>
public sealed class ApiForm(ILogger logger, IReadOnlyDictionary<string, string> fieldLabels) : FormState(fieldLabels)
{
    private const string UnexpectedError = "This could not be saved. Try again in a moment.";

    /// <summary>Runs <paramref name="request"/>; returns its response, or <see langword="null"/> when it failed.</summary>
    public async Task<TResponse?> SubmitAsync<TResponse>(Func<Task<HttpResponseMessage>> request) where TResponse : class
    {
        Start();
        try
        {
            using var response = await request();
            if (response.IsSuccessStatusCode)
            {
                return await response.Content.ReadFromJsonAsync<TResponse>();
            }

            await ShowErrorAsync(response);
            return null;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            logger.LogError(ex, "A request to the API failed.");
            SetError(UnexpectedError);
            return null;
        }
        finally
        {
            Finish();
        }
    }

    private async Task ShowErrorAsync(HttpResponseMessage response)
    {
        // Only a problem the API describes is for the user, not a failure of the API or of the way to it.
        var isProblem = (int)response.StatusCode < 500 && response.Content.Headers.ContentType?.MediaType == "application/problem+json";
        var problem = isProblem ? await response.Content.ReadFromJsonAsync<ApiProblem>() : null;
        if (problem?.Errors is not { Count: > 0 } errors)
        {
            SetError(problem?.Detail ?? UnexpectedError);
            return;
        }

        foreach (var (field, messages) in errors)
        {
            SetFieldError(field, string.Join(" ", messages));
        }
    }

    private sealed record ApiProblem(string? Detail, Dictionary<string, string[]>? Errors);
}
