namespace Oire.MastoSharp.Streaming;

/// <summary>A socket of <see cref="InMemoryStreamingTransport"/>, reading from its queue.</summary>
internal sealed class InMemoryStreamingSession: IStreamingSession {
    private readonly InMemoryStreamingTransport transport;
    private bool closed;
    private bool disposed;

    public InMemoryStreamingSession(InMemoryStreamingTransport transport) => this.transport = transport;

    public Task SendTextAsync(string text, CancellationToken cancellationToken) {
        ArgumentNullException.ThrowIfNull(text);
        ObjectDisposedException.ThrowIf(disposed, this);
        cancellationToken.ThrowIfCancellationRequested();

        if (closed) {
            throw new InvalidOperationException("The socket is closed.");
        }

        transport.RecordSent(text);

        return Task.CompletedTask;
    }

    public async Task<StreamingFrame?> ReceiveAsync(CancellationToken cancellationToken) {
        ObjectDisposedException.ThrowIf(disposed, this);

        if (closed) {
            return null;
        }

        var (frame, failure) = await transport.ReadAsync(cancellationToken).ConfigureAwait(false);

        if (failure is null) {
            return frame;
        }

        closed = true;

        return ReferenceEquals(failure, InMemoryStreamingTransport.CloseMarker) ? null : throw failure;
    }

    public ValueTask DisposeAsync() {
        disposed = true;

        return ValueTask.CompletedTask;
    }
}
