using Oire.MastoSharp.Streaming;

namespace Oire.MastoSharp.Tests.TestSupport;

/// <summary>
/// Reads a <see cref="StreamingConnection"/>'s events one at a time, failing the test with a
/// <see cref="TimeoutException"/> instead of hanging when the next one does not come.
/// </summary>
public sealed class StreamEventReader: IAsyncDisposable {
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    private readonly IAsyncEnumerator<StreamEvent> enumerator;

    public StreamEventReader(StreamingConnection connection) =>
        enumerator = connection.ReadEventsAsync().GetAsyncEnumerator();

    /// <summary>Reads the next event; fails when the enumeration ends instead.</summary>
    public async Task<StreamEvent> NextAsync() {
        (await MoveNextAsync()).Should().BeTrue("another event was expected");

        return enumerator.Current;
    }

    /// <summary>Reads the next event, which must be a <typeparamref name="T"/>.</summary>
    public async Task<T> NextAsync<T>() where T : StreamEvent =>
        (await NextAsync()).Should().BeOfType<T>().Subject;

    /// <summary>Moves to the next event, within the timeout.</summary>
    public Task<bool> MoveNextAsync() => enumerator.MoveNextAsync().AsTask().WaitAsync(Timeout);

    public ValueTask DisposeAsync() => enumerator.DisposeAsync();
}
