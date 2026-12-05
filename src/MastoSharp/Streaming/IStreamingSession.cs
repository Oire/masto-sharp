namespace Oire.MastoSharp.Streaming;

/// <summary>
/// One open socket of an <see cref="IStreamingTransport"/>. The connection reads from it on one
/// task, sends to it one message at a time, and disposes it when it is done.
/// </summary>
public interface IStreamingSession: IAsyncDisposable {
    /// <summary>Sends a text message (a multiplexed subscribe or unsubscribe).</summary>
    /// <param name="text">The message.</param>
    /// <param name="cancellationToken">Cancels sending.</param>
    /// <returns>A task that completes once the message is sent.</returns>
    Task SendTextAsync(string text, CancellationToken cancellationToken);

    /// <summary>Receives the next frame.</summary>
    /// <param name="cancellationToken">Cancels receiving.</param>
    /// <returns>
    /// The next frame, or <see langword="null"/> when the server closed the socket. A socket that
    /// fails otherwise throws.
    /// </returns>
    Task<StreamingFrame?> ReceiveAsync(CancellationToken cancellationToken);
}
