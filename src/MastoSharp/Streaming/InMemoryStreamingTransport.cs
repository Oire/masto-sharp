using System.Threading.Channels;

namespace Oire.MastoSharp.Streaming;

/// <summary>
/// A streaming transport for tests, with no network: what the test queues is what the connection
/// receives. Pass it in <see cref="StreamingOptions.Transport"/>, queue events
/// (<see cref="Enqueue"/>) or server messages (<see cref="EnqueueMessage"/>), drop the socket
/// (<see cref="Disconnect"/>) or refuse the next one (<see cref="FailNextConnect"/>), and read what
/// the connection sent (<see cref="SentMessages"/>) and where it connected
/// (<see cref="Connections"/>). It is safe to use from several threads at once.
/// </summary>
/// <remarks>
/// Events, messages and disconnects are delivered in the order they were queued, to the socket that
/// reads next; what is queued while no socket is open waits for the next one. A disconnect drops
/// the socket that reads it, and the connection reconnects as it would from a real drop: a
/// <see cref="DisconnectedEvent"/>, the reconnect delay (on <see cref="MastodonClientOptions.TimeProvider"/>),
/// then a <see cref="ConnectedEvent"/>. With a socket per stream, the sockets take turns at one queue.
/// </remarks>
public sealed class InMemoryStreamingTransport: IStreamingTransport {
    private readonly Channel<(StreamingFrame? Frame, Exception? Failure)> queue =
        Channel.CreateUnbounded<(StreamingFrame? Frame, Exception? Failure)>();
    private readonly Lock gate = new();
    private readonly Queue<int> failures = new();
    private readonly List<string> sentMessages = [];
    private readonly List<Uri> connections = [];

    /// <summary>
    /// Marks a queued close, which a session answers as a server's close (no frame), not as a failure.
    /// </summary>
    internal static Exception CloseMarker { get; } = new InvalidOperationException("The server closed the socket.");

    /// <summary>
    /// Gets the messages the connection sent, oldest first: the multiplexed subscribe and
    /// unsubscribe messages.
    /// </summary>
    public IReadOnlyList<string> SentMessages {
        get {
            lock (gate) {
                return [.. sentMessages];
            }
        }
    }

    /// <summary>
    /// Gets the address of every socket the connection opened, oldest first; a refused one is not
    /// counted.
    /// </summary>
    public IReadOnlyList<Uri> Connections {
        get {
            lock (gate) {
                return [.. connections];
            }
        }
    }

    /// <summary>Queues an event, which the connection passes to its reader as it is.</summary>
    /// <param name="streamEvent">The event.</param>
    /// <exception cref="ArgumentNullException"><paramref name="streamEvent"/> is <see langword="null"/>.</exception>
    public void Enqueue(StreamEvent streamEvent) =>
        queue.Writer.TryWrite((StreamingFrame.FromEvent(streamEvent), null));

    /// <summary>
    /// Queues a message as a streaming server sends it, such as
    /// <c>{"stream":["user"],"event":"delete","payload":"123"}</c>, which the connection parses.
    /// </summary>
    /// <param name="json">The message.</param>
    /// <exception cref="ArgumentNullException"><paramref name="json"/> is <see langword="null"/>.</exception>
    public void EnqueueMessage(string json) => queue.Writer.TryWrite((StreamingFrame.FromText(json), null));

    /// <summary>
    /// Queues a drop: the socket that reads it fails with <paramref name="exception"/>, or, when it is
    /// <see langword="null"/>, closes as a server closes it.
    /// </summary>
    /// <param name="exception">What the socket fails with, or <see langword="null"/> for a close.</param>
    public void Disconnect(Exception? exception = null) =>
        queue.Writer.TryWrite((null, exception ?? CloseMarker));

    /// <summary>
    /// Refuses the next socket the connection opens, as a server refuses a WebSocket handshake with
    /// <paramref name="statusCode"/>: 401 ends the connection, anything else makes it retry. Called
    /// several times, it refuses as many sockets in turn.
    /// </summary>
    /// <param name="statusCode">The handshake's HTTP status.</param>
    public void FailNextConnect(int statusCode) {
        lock (gate) {
            failures.Enqueue(statusCode);
        }
    }

    /// <inheritdoc/>
    public Task<IStreamingSession> ConnectAsync(
        Uri url, IReadOnlyList<string> subprotocols, CancellationToken cancellationToken) {
        ArgumentNullException.ThrowIfNull(url);
        cancellationToken.ThrowIfCancellationRequested();

        lock (gate) {
            if (failures.TryDequeue(out var statusCode)) {
                return Task.FromException<IStreamingSession>(new StreamingConnectException(statusCode, null));
            }

            connections.Add(url);
        }

        return Task.FromResult<IStreamingSession>(new InMemoryStreamingSession(this));
    }

    internal ValueTask<(StreamingFrame? Frame, Exception? Failure)> ReadAsync(CancellationToken cancellationToken) =>
        queue.Reader.ReadAsync(cancellationToken);

    internal void RecordSent(string text) {
        lock (gate) {
            sentMessages.Add(text);
        }
    }
}
