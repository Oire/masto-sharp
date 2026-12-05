using System.Buffers;
using System.Net.WebSockets;
using System.Text;

namespace Oire.MastoSharp.Streaming;

/// <summary>One open <see cref="ClientWebSocket"/> of <see cref="WebSocketStreamingTransport"/>.</summary>
internal sealed class WebSocketStreamingSession: IStreamingSession {
    private const int ChunkSize = 16 * 1024;
    private static readonly TimeSpan CloseTimeout = TimeSpan.FromSeconds(2);

    private readonly ClientWebSocket socket;

    public WebSocketStreamingSession(ClientWebSocket socket) => this.socket = socket;

    public async Task SendTextAsync(string text, CancellationToken cancellationToken) =>
        await socket
            .SendAsync(Encoding.UTF8.GetBytes(text), WebSocketMessageType.Text, endOfMessage: true, cancellationToken)
            .ConfigureAwait(false);

    public async Task<StreamingFrame?> ReceiveAsync(CancellationToken cancellationToken) {
        var buffer = new ArrayBufferWriter<byte>(ChunkSize);

        while (true) {
            ValueWebSocketReceiveResult result;

            try {
                result = await socket.ReceiveAsync(buffer.GetMemory(ChunkSize), cancellationToken)
                    .ConfigureAwait(false);
            } catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested) {
                // An aborted socket ends a pending receive as canceled, with the cause inside (a
                // keep-alive timeout's WebSocketException in an AggregateException): pass on the cause.
                throw FindCause(exception) ?? new WebSocketException(
                    WebSocketError.Faulted, "The WebSocket was aborted.", exception);
            }

            if (result.MessageType == WebSocketMessageType.Close) {
                return null;
            }

            buffer.Advance(result.Count);

            if (result.EndOfMessage) {
                return StreamingFrame.FromText(Encoding.UTF8.GetString(buffer.WrittenSpan));
            }
        }
    }

    private static WebSocketException? FindCause(Exception exception) {
        // An AggregateException's InnerException is its first inner exception.
        for (var inner = exception.InnerException; inner is not null; inner = inner.InnerException) {
            if (inner is WebSocketException cause) {
                return cause;
            }
        }

        return null;
    }

    public async ValueTask DisposeAsync() {
        if (socket.State is WebSocketState.Open or WebSocketState.CloseReceived) {
            using var timeoutSource = new CancellationTokenSource(CloseTimeout);

            try {
                await socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, null, timeoutSource.Token)
                    .ConfigureAwait(false);
            } catch (Exception exception) when (exception is WebSocketException or OperationCanceledException
                or ObjectDisposedException or IOException) {
                // The socket is going away either way.
            }
        }

        socket.Dispose();
    }
}
