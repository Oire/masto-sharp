using Oire.MastoSharp.Models;

namespace Oire.MastoSharp.Streaming;

/// <summary>
/// How <see cref="StreamingApi.ConnectAsync"/> connects: where to, how the token goes, one socket
/// or one per stream, the buffer, the reconnect delays and the keep-alive.
/// </summary>
public sealed record StreamingOptions {
    /// <summary>
    /// Gets the server's instance document, whose streaming address
    /// (<see cref="InstanceUrls.Streaming"/>) names the streaming host where it differs from the
    /// API host, or <see langword="null"/> (the default) to stream from the client's
    /// <see cref="MastodonClient.BaseUri"/>. A <c>wss</c> address on the same host and port as an
    /// <c>http</c> client (GoToSocial served over plain HTTP) is used over <c>ws</c>.
    /// </summary>
    public Instance? Instance { get; init; }

    /// <summary>
    /// Gets whether to send the access token as the <c>access_token</c> query parameter instead of
    /// the <c>Sec-WebSocket-Protocol</c> header. The default is <see langword="false"/>; turn it on
    /// for a server or proxy that drops the header. The query may end up in a server's or proxy's
    /// logs.
    /// </summary>
    public bool TokenInQuery { get; init; }

    /// <summary>
    /// Gets whether one socket carries every subscription or each stream has its own. The default,
    /// <see cref="MultiplexMode.Auto"/>, decides from the client's server.
    /// </summary>
    public MultiplexMode Multiplex { get; init; }

    /// <summary>
    /// Gets how many events wait for the reader before the oldest are dropped (and an
    /// <see cref="EventsDroppedEvent"/> says how many). The default is 1000.
    /// </summary>
    public int BufferSize { get; init; } = 1000;

    /// <summary>
    /// Gets the longest wait between reconnect attempts. The wait starts at 1 second and doubles
    /// with each failure, with 20% jitter either way, up to this; it starts again at 1 second once
    /// a socket has stayed open for 60 seconds. The default is 60 seconds.
    /// </summary>
    public TimeSpan MaxReconnectDelay { get; init; } = TimeSpan.FromSeconds(60);

    /// <summary>
    /// Gets how often the socket sends a WebSocket ping. The default is 30 seconds;
    /// <see cref="TimeSpan.Zero"/> sends none.
    /// </summary>
    public TimeSpan KeepAliveInterval { get; init; } = TimeSpan.FromSeconds(30);

    /// <summary>
    /// Gets how long the socket waits for the answer to a ping before it counts the connection as
    /// dead and reconnects, so a connection that died silently fails within
    /// <see cref="KeepAliveInterval"/> and this. The default is 30 seconds;
    /// <see cref="Timeout.InfiniteTimeSpan"/> never gives up.
    /// </summary>
    public TimeSpan KeepAliveTimeout { get; init; } = TimeSpan.FromSeconds(30);

    /// <summary>
    /// Gets the transport that opens the sockets, or <see langword="null"/> (the default) for the
    /// library's own over <see cref="System.Net.WebSockets.ClientWebSocket"/>. Tests pass an
    /// <see cref="InMemoryStreamingTransport"/>.
    /// </summary>
    public IStreamingTransport? Transport { get; init; }

    /// <summary>
    /// Gets a hook that sets up each <see cref="System.Net.WebSockets.ClientWebSocket"/> before it
    /// connects, or <see langword="null"/> (the default) for none: a proxy, a client certificate, a
    /// certificate check for a server with a private root, or a header. It is called on every
    /// connect, each reconnect included, after the library has set its own options, so what it sets
    /// wins. It is not called with a <see cref="Transport"/> of the caller's own. REST calls take
    /// the same settings from the <see cref="System.Net.Http.HttpClient"/> in
    /// <see cref="MastodonClientOptions.HttpClient"/>.
    /// </summary>
    public Action<System.Net.WebSockets.ClientWebSocketOptions>? ConfigureWebSocket { get; init; }

    /// <summary>Gets the random source of the reconnect jitter; tests pass a seeded one.</summary>
    internal Random? Random { get; init; }

    internal void Validate(string paramName) {
        if (BufferSize < 1) {
            throw new ArgumentException("The buffer size must be at least 1.", paramName);
        }

        if (MaxReconnectDelay <= TimeSpan.Zero) {
            throw new ArgumentException("The longest reconnect delay must be positive.", paramName);
        }

        if (KeepAliveInterval < TimeSpan.Zero && KeepAliveInterval != Timeout.InfiniteTimeSpan) {
            throw new ArgumentException("The keep-alive interval must not be negative.", paramName);
        }

        if (KeepAliveTimeout <= TimeSpan.Zero && KeepAliveTimeout != Timeout.InfiniteTimeSpan) {
            throw new ArgumentException("The keep-alive timeout must be positive.", paramName);
        }
    }
}
