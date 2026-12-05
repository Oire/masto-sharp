using System.Net.WebSockets;

namespace Oire.MastoSharp.Streaming;

/// <summary>
/// The library's own streaming transport: a <see cref="ClientWebSocket"/> per socket, with the
/// keep-alive of <see cref="StreamingOptions"/>, the client's <c>User-Agent</c>, and the
/// handshake's status kept so a refused token (401) can be told from a network failure.
/// </summary>
internal sealed class WebSocketStreamingTransport: IStreamingTransport {
    private readonly StreamingOptions options;
    private readonly MastodonClientOptions clientOptions;

    public WebSocketStreamingTransport(StreamingOptions options, MastodonClientOptions clientOptions) {
        this.options = options;
        this.clientOptions = clientOptions;
    }

    public async Task<IStreamingSession> ConnectAsync(
        Uri url, IReadOnlyList<string> subprotocols, CancellationToken cancellationToken) {
        var socket = new ClientWebSocket();

        try {
            socket.Options.CollectHttpResponseDetails = true;
            socket.Options.KeepAliveInterval = options.KeepAliveInterval;
            socket.Options.KeepAliveTimeout = options.KeepAliveTimeout;
            socket.Options.SetRequestHeader("User-Agent", clientOptions.UserAgent);

            foreach (var subprotocol in subprotocols) {
                try {
                    socket.Options.AddSubProtocol(subprotocol);
                } catch (ArgumentException) {
                    // Not the socket's own exception, whose message repeats the value: the access token.
                    throw new ArgumentException(
                        "A WebSocket subprotocol (the access token) has a character the Sec-WebSocket-Protocol "
                        + "header cannot carry, such as a space or a line break.",
                        nameof(subprotocols));
                }
            }

            options.ConfigureWebSocket?.Invoke(socket.Options);

            using var timeoutSource =
                new CancellationTokenSource(clientOptions.RequestTimeout, clientOptions.TimeProvider);
            using var linkedSource =
                CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeoutSource.Token);

            try {
                await socket.ConnectAsync(url, linkedSource.Token).ConfigureAwait(false);
            } catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) {
                throw;
            } catch (Exception exception) when (exception is WebSocketException or HttpRequestException
                or IOException or OperationCanceledException) {
                // Not the address in the message: its query may hold the access token.
                var status = (int)socket.HttpStatusCode;

                throw new StreamingConnectException(status == 0 ? null : status, exception);
            }

            return new WebSocketStreamingSession(socket);
        } catch {
            socket.Dispose();

            throw;
        }
    }
}
