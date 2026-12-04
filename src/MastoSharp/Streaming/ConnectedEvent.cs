namespace Oire.MastoSharp.Streaming;

/// <summary>
/// The connection opened a socket and subscribed it to every stream it carries. After a reconnect
/// (<see cref="IsReconnect"/>), events sent while it was down are lost: the client fetches what it
/// missed for each view with <see cref="Pagination.FetchNewerAsync"/>, from the newest item it
/// has, and merges by ID with what the stream delivers from then on.
/// </summary>
public sealed record ConnectedEvent: StreamEvent {
    /// <summary>Initializes the event.</summary>
    /// <param name="isReconnect">Whether a socket was open before and dropped.</param>
    /// <param name="disconnectedAt">When the earlier socket dropped, or <see langword="null"/>.</param>
    /// <param name="lastEventAt">When the last event before the drop arrived, or <see langword="null"/>.</param>
    /// <param name="streams">
    /// The stream of the socket, when each stream has its own; empty when one socket carries every
    /// subscription.
    /// </param>
    public ConnectedEvent(
        bool isReconnect, DateTimeOffset? disconnectedAt, DateTimeOffset? lastEventAt, IReadOnlyList<string> streams)
        : base(streams) {
        IsReconnect = isReconnect;
        DisconnectedAt = disconnectedAt;
        LastEventAt = lastEventAt;
    }

    /// <summary>
    /// Gets whether this socket replaces one that dropped, so events may have been missed in
    /// between; <see langword="false"/> for the first socket.
    /// </summary>
    public bool IsReconnect { get; }

    /// <summary>
    /// Gets when the earlier socket dropped, or <see langword="null"/> for the first socket.
    /// </summary>
    public DateTimeOffset? DisconnectedAt { get; }

    /// <summary>
    /// Gets when the last event before the drop arrived, or <see langword="null"/> when none had.
    /// </summary>
    public DateTimeOffset? LastEventAt { get; }
}
