namespace Oire.MastoSharp.Streaming;

/// <summary>
/// An event the library does not know, or one whose payload it could not read: the event's name
/// and its payload as the server sent them, so newer events (and the other servers' own) still
/// reach the caller.
/// </summary>
public sealed record UnknownStreamEvent: StreamEvent {
    /// <summary>Initializes the event.</summary>
    /// <param name="eventName">The event's name, or an empty string for a message that names none.</param>
    /// <param name="payload">The event's payload as sent, or <see langword="null"/> when it has none.</param>
    /// <param name="streams">The streams it came on (<see cref="StreamEvent.Streams"/>).</param>
    /// <exception cref="ArgumentNullException"><paramref name="eventName"/> is <see langword="null"/>.</exception>
    public UnknownStreamEvent(string eventName, string? payload, IReadOnlyList<string> streams) : base(streams) {
        ArgumentNullException.ThrowIfNull(eventName);
        EventName = eventName;
        Payload = payload;
    }

    /// <summary>
    /// Gets the event's name as the server sent it (such as <c>notification</c>, for one whose
    /// payload could not be read), or an empty string for a message that names none, or that is
    /// not JSON at all.
    /// </summary>
    public string EventName { get; }

    /// <summary>
    /// Gets the event's payload as sent (usually JSON), the whole message when it is not JSON, or
    /// <see langword="null"/> when there is none.
    /// </summary>
    public string? Payload { get; }
}
