namespace Oire.MastoSharp.Streaming;

/// <summary>
/// A socket dropped, or opening one failed; the connection tries again after
/// <see cref="RetryIn"/>, and a <see cref="ConnectedEvent"/> follows once it succeeds.
/// </summary>
public sealed record DisconnectedEvent: StreamEvent {
    /// <summary>Initializes the event.</summary>
    /// <param name="exception">What failed, or <see langword="null"/> when the server closed the socket.</param>
    /// <param name="retryIn">How long the connection waits before it tries again.</param>
    /// <param name="streams">
    /// The stream of the socket, when each stream has its own; empty when one socket carries every
    /// subscription.
    /// </param>
    public DisconnectedEvent(Exception? exception, TimeSpan retryIn, IReadOnlyList<string> streams) : base(streams) {
        Exception = exception;
        RetryIn = retryIn;
    }

    /// <summary>
    /// Gets what failed: a <see cref="StreamingConnectException"/> for a refused handshake, the
    /// socket's own exception for a dropped one (a keep-alive timeout among them); or
    /// <see langword="null"/> when the server closed the socket.
    /// </summary>
    public Exception? Exception { get; }

    /// <summary>Gets how long the connection waits before it tries again.</summary>
    public TimeSpan RetryIn { get; }
}
