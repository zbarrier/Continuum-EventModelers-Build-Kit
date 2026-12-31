using Continuum.Orleans.Streams;
using Continuum.Streaming;
using Continuum.Streaming.Orleans;

using Helpdesk.SharedKernel;
using Helpdesk.Tickets.Abstractions.TicketAggregate;

using Orleans.Runtime;
using Orleans.Streams;
using Orleans.TestingHost;

namespace Helpdesk.Tickets.Tests;

/// <summary>Delivers a ticket's event the way the KurrentDB stream providers do, to test that a grain is subscribed to it.</summary>
internal static class TicketStreamPublisher
{
    private static long _position;

    public static Task PublishAsync(this TestCluster cluster, string providerName, string streamNamespace, TicketEvent evt)
        => cluster.PublishAsync(providerName, streamNamespace, evt.TicketId, evt);

    public static async Task PublishAsync(this TestCluster cluster, string providerName, string streamNamespace, string key, TicketEvent evt)
    {
        var position = (ulong)Interlocked.Increment(ref _position);
        await cluster.Client.GetStreamProvider(providerName)
            .GetStream<IStreamedEvent<object>>(StreamId.Create(streamNamespace, key))
            .OnNextAsync(new StreamedEvent<object>(
                Guid.NewGuid(),
                evt.GetType().Name,
                new StreamName(TicketStreams.Prefix + key, TicketStreams.Category, null, key),
                position,
                new StreamedEventCursor(HelpdeskStorage.KurrentDBConnectionName, TicketStreams.Category, key, position, 0),
                evt.OccurredAt.UtcDateTime,
                evt));
    }

    /// <summary>Polls until <paramref name="read"/> returns a value, for up to 15 seconds.</summary>
    public static async Task<T> WaitForAsync<T>(Func<Task<T?>> read) where T : class
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        while (true)
        {
            if (await read() is { } value)
            {
                return value;
            }
            await Task.Delay(50, timeout.Token);
        }
    }
}
