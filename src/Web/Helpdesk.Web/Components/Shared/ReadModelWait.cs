using Continuum.CSharpFunctionalExtensions;

namespace Helpdesk.Web.Components.Shared;

/// <summary>Waits for a read model to show a command's result. The read models follow the events with a short delay.</summary>
public static class ReadModelWait
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(200);

    /// <summary>
    ///     Reads until <paramref name="isUpToDate"/> accepts the result, for at most a few seconds. Returns the last result,
    ///     so the page shows what there is when the read model is late.
    /// </summary>
    public static async Task<Result<T>> UntilAsync<T>(
        Func<Task<Result<T>>> read, Func<Result<T>, bool> isUpToDate, CancellationToken cancellationToken = default)
    {
        var started = TimeProvider.System.GetTimestamp();
        while (true)
        {
            var result = await read();
            if (isUpToDate(result) || TimeProvider.System.GetElapsedTime(started) >= Timeout)
            {
                return result;
            }

            await Task.Delay(Interval, cancellationToken);
        }
    }
}
