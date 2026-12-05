namespace Oire.MastoSharp.Streaming;

/// <summary>
/// One thing an <see cref="IStreamingSession"/> received: either a message from the server, which
/// the connection parses (<see cref="FromText"/>), or an event the connection passes to the reader
/// as it is (<see cref="FromEvent"/>), which lets a test transport deliver events it built itself.
/// </summary>
public sealed class StreamingFrame {
    private StreamingFrame(string? text, StreamEvent? streamEvent) {
        Text = text;
        Event = streamEvent;
    }

    /// <summary>Gets the server's message, or <see langword="null"/> for a frame that holds an event.</summary>
    public string? Text { get; }

    /// <summary>
    /// Gets the event to pass on as it is, or <see langword="null"/> for a frame that holds a message.
    /// </summary>
    public StreamEvent? Event { get; }

    /// <summary>Creates a frame holding a message from the server, which the connection parses.</summary>
    /// <param name="text">The message, as the server sent it (JSON).</param>
    /// <returns>The frame.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="text"/> is <see langword="null"/>.</exception>
    public static StreamingFrame FromText(string text) {
        ArgumentNullException.ThrowIfNull(text);

        return new StreamingFrame(text, null);
    }

    /// <summary>Creates a frame holding an event, which the connection passes to the reader as it is.</summary>
    /// <param name="streamEvent">The event.</param>
    /// <returns>The frame.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="streamEvent"/> is <see langword="null"/>.</exception>
    public static StreamingFrame FromEvent(StreamEvent streamEvent) {
        ArgumentNullException.ThrowIfNull(streamEvent);

        return new StreamingFrame(null, streamEvent);
    }
}
