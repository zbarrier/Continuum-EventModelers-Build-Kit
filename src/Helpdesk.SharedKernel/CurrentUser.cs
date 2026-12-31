using Orleans.Runtime;

namespace Helpdesk.SharedKernel;

/// <summary>Who runs a command, which every event records as its <c>InitiatedBy</c>.</summary>
/// <remarks>
///     The starter has no sign-in, so a command that no automation runs is recorded as <see cref="Anonymous"/>. When you add
///     authentication, change <see cref="InitiatedBy"/> to read the signed-in user; the grains stay as they are. Never take
///     the user from a command or an HTTP request body, since the caller could name anyone.
/// </remarks>
public static class CurrentUser
{
    /// <summary>The user recorded while the app has no sign-in.</summary>
    public const string Anonymous = "anonymous";

    private const string RequestContextKey = "Helpdesk.InitiatedBy";

    /// <summary>The user or automation running the current grain call.</summary>
    public static string InitiatedBy => RequestContext.Get(RequestContextKey) as string ?? Anonymous;

    /// <summary>Runs <paramref name="action"/>, and the grain calls it makes, as an automation.</summary>
    public static async Task<T> RunAsAutomationAsync<T>(string automationName, Func<Task<T>> action)
    {
        var previous = RequestContext.Get(RequestContextKey);
        RequestContext.Set(RequestContextKey, $"automation:{automationName}");
        try
        {
            return await action();
        }
        finally
        {
            if (previous is null)
            {
                RequestContext.Remove(RequestContextKey);
            }
            else
            {
                RequestContext.Set(RequestContextKey, previous);
            }
        }
    }
}
