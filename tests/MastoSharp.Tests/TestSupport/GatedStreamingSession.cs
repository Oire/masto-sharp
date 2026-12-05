using Oire.MastoSharp.Streaming;

namespace Oire.MastoSharp.Tests.TestSupport;

/// <summary>A socket of <see cref="GatedStreamingTransport"/>: its sends pass the transport's gate first.</summary>
internal sealed class GatedStreamingSession(GatedStreamingTransport transport, IStreamingSession inner)
    : IStreamingSession {
    public async Task SendTextAsync(string text, CancellationToken cancellationToken) {
        await transport.BeforeSendAsync(cancellationToken);
        await inner.SendTextAsync(text, cancellationToken);
    }

    public Task<StreamingFrame?> ReceiveAsync(CancellationToken cancellationToken) =>
        inner.ReceiveAsync(cancellationToken);

    public ValueTask DisposeAsync() => inner.DisposeAsync();
}
