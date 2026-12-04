namespace Oire.MastoSharp.Streaming;

/// <summary>
/// Something a <see cref="StreamingConnection"/> delivers: an event from the server (a new post, a
/// notification, a deletion), or one about the connection itself (connected, disconnected, events
/// dropped). <see cref="StreamingConnection.ReadEventsAsync"/> yields them in order.
/// </summary>
/// <remarks>
/// Every event type has a public constructor, so an application can build any of them in its own
/// tests and pass them through <see cref="InMemoryStreamingTransport"/>.
/// </remarks>
public abstract record StreamEvent {
    /// <summary>Initializes the event with the streams it came on.</summary>
    /// <param name="streams">
    /// The streams the message names, such as <c>["user"]</c> or <c>["hashtag", "cats"]</c>;
    /// <see langword="null"/> reads as empty.
    /// </param>
    protected StreamEvent(IReadOnlyList<string> streams) => Streams = streams ?? [];

    /// <summary>
    /// Gets the streams the event came on, as the server's message names them: the stream's name,
    /// then its hashtag or list where it has one (<c>["user"]</c>, <c>["hashtag", "cats"]</c>,
    /// <c>["list", "12"]</c>). Empty when the message names none, and for an event about a socket
    /// that carries every subscription.
    /// </summary>
    public IReadOnlyList<string> Streams { get; }
}
