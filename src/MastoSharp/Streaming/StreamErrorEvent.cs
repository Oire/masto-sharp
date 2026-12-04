namespace Oire.MastoSharp.Streaming;

/// <summary>
/// An error message from the streaming server (<c>{"error", "status"}</c>), such as a stream it
/// does not know or one the user may not read. The connection stays open.
/// </summary>
public sealed record StreamErrorEvent: StreamEvent {
    /// <summary>Initializes the event.</summary>
    /// <param name="error">The server's message.</param>
    /// <param name="statusCode">The HTTP status the server gives the error, or <see langword="null"/>.</param>
    /// <param name="streams">The streams it came on (<see cref="StreamEvent.Streams"/>).</param>
    /// <exception cref="ArgumentNullException"><paramref name="error"/> is <see langword="null"/>.</exception>
    public StreamErrorEvent(string error, int? statusCode, IReadOnlyList<string> streams) : base(streams) {
        ArgumentNullException.ThrowIfNull(error);
        Error = error;
        StatusCode = statusCode;
    }

    /// <summary>Gets the server's message.</summary>
    public string Error { get; }

    /// <summary>
    /// Gets the HTTP status the server gives the error, or <see langword="null"/> when it gives none.
    /// </summary>
    public int? StatusCode { get; }
}
