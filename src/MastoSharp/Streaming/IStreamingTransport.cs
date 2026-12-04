namespace Oire.MastoSharp.Streaming;

/// <summary>
/// Opens the sockets a <see cref="StreamingConnection"/> reads from
/// (<see cref="StreamingOptions.Transport"/>). The library's own transport is a
/// <see cref="System.Net.WebSockets.ClientWebSocket"/>; tests use
/// <see cref="InMemoryStreamingTransport"/>.
/// </summary>
public interface IStreamingTransport {
    /// <summary>Opens a socket.</summary>
    /// <param name="url">
    /// The streaming address (<c>wss://…/api/v1/streaming</c>), with the stream in its query on a
    /// socket of its own, and the access token there with <see cref="StreamingOptions.TokenInQuery"/>.
    /// </param>
    /// <param name="subprotocols">
    /// The WebSocket subprotocols to offer: the access token, unless it goes in the query or there
    /// is none.
    /// </param>
    /// <param name="cancellationToken">Cancels opening the socket.</param>
    /// <returns>The open session.</returns>
    /// <exception cref="StreamingConnectException">
    /// The socket could not be opened; its <see cref="StreamingConnectException.StatusCode"/> is the
    /// handshake's HTTP status when the server answered. A 401 ends the connection for good.
    /// </exception>
    Task<IStreamingSession> ConnectAsync(
        Uri url, IReadOnlyList<string> subprotocols, CancellationToken cancellationToken);
}
