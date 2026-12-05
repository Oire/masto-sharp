using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using System.Threading.Channels;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Oire.MastoSharp.Streaming;

/// <summary>
/// A streaming connection for one account (<see cref="StreamingApi.ConnectAsync"/>): the streams it
/// subscribes to, and the events they deliver, read with <see cref="ReadEventsAsync"/>. It keeps
/// itself connected: a socket that drops (an error, a close, or no answer to a keep-alive ping) is
/// opened again after a growing delay, and every subscription sent again.
/// </summary>
/// <remarks>
/// <para>
/// The reader sees the connection's own events in order with the server's: a
/// <see cref="ConnectedEvent"/> once a socket is open and subscribed, a
/// <see cref="DisconnectedEvent"/> when it drops, with the delay before the next attempt, then a
/// <see cref="ConnectedEvent"/> with <see cref="ConnectedEvent.IsReconnect"/> once it is back.
/// </para>
/// <para>
/// Filling the gap is the caller's, which knows its views: on a <see cref="ConnectedEvent"/> with
/// <see cref="ConnectedEvent.IsReconnect"/>, or an <see cref="EventsDroppedEvent"/>, it fetches what
/// it missed for each view with <see cref="Pagination.FetchNewerAsync"/>, from the newest item it
/// has, and merges by ID with what the stream delivers from then on.
/// </para>
/// <para>
/// Events wait in a buffer of <see cref="StreamingOptions.BufferSize"/>; when the reader falls
/// behind, the oldest are dropped, and the reader receives one <see cref="EventsDroppedEvent"/>
/// with their number before the next event. A handshake the server answers with 401 ends the
/// connection: the reader's enumeration throws a <see cref="MastodonUnauthorizedException"/>; so
/// does a setting no socket can be opened with, with an <see cref="ArgumentException"/>.
/// </para>
/// <para>
/// Subscribing and unsubscribing are safe from several threads at once; one reader at a time.
/// </para>
/// </remarks>
public sealed partial class StreamingConnection: IAsyncDisposable {
    private const string Subscribe = "subscribe";
    private const string Unsubscribe = "unsubscribe";

    private readonly Uri streamingUri;
    private readonly string? accessToken;
    private readonly StreamingOptions options;
    private readonly IStreamingTransport transport;
    private readonly TimeProvider timeProvider;
    private readonly Random random;
    private readonly ILogger logger;
    private readonly StreamMessageParser parser;
    private readonly Channel<StreamEvent> channel;
    private readonly CancellationTokenSource stopSource = new();
    private readonly SemaphoreSlim sendGate = new(1, 1);
    private readonly Lock gate = new();
    private readonly List<StreamName> subscriptions = [];
    private readonly Dictionary<StreamName, (CancellationTokenSource Stop, Task Loop)> streamLoops = [];
    // Loops UnsubscribeAsync took out of streamLoops and is still stopping, which DisposeAsync waits for.
    private readonly HashSet<Task> stoppingLoops = [];
    // Streams unsubscribed on the shared socket and not subscribed again, whose events still in
    // flight (or sent by a server that ignores unsubscribe) the connection drops.
    private readonly HashSet<StreamName> endedStreams = [];
    private Task? multiplexedLoop;
    private IStreamingSession? currentSession;
    // Cancels currentSession's receive, to drop it after a failed send, and what that send failed with.
    private CancellationTokenSource? currentSessionStop;
    private Exception? currentSessionFailure;
    private Exception? terminalException;
    private int droppedCount;
    private int reading;
    private bool disposed;

    internal StreamingConnection(
        Uri streamingUri, string? accessToken, MultiplexMode mode, StreamingOptions options,
        MastodonClientOptions clientOptions) {
        this.streamingUri = streamingUri;
        this.accessToken = accessToken;
        this.options = options;
        Mode = mode;
        transport = options.Transport ?? new WebSocketStreamingTransport(options, clientOptions);
        timeProvider = clientOptions.TimeProvider;
        random = options.Random ?? Random.Shared;
        logger = clientOptions.LoggerFactory?.CreateLogger<StreamingConnection>()
            ?? NullLogger<StreamingConnection>.Instance;
        parser = new StreamMessageParser(logger);
        channel = Channel.CreateBounded<StreamEvent>(
            new BoundedChannelOptions(options.BufferSize) {
                FullMode = BoundedChannelFullMode.DropOldest,
                SingleReader = true,
            },
            _ => Interlocked.Increment(ref droppedCount));
    }

    /// <summary>
    /// Gets whether the connection carries every subscription on one socket
    /// (<see cref="MultiplexMode.Multiplexed"/>) or opens one per stream
    /// (<see cref="MultiplexMode.PerStream"/>): the mode asked for, or what
    /// <see cref="MultiplexMode.Auto"/> chose.
    /// </summary>
    public MultiplexMode Mode { get; }

    /// <summary>Gets the streams the connection is subscribed to, in the order they were subscribed.</summary>
    public IReadOnlyList<StreamName> Subscriptions {
        get {
            lock (gate) {
                return [.. subscriptions];
            }
        }
    }

    /// <summary>Gets how many events the buffer has dropped and the reader has not been told of yet.</summary>
    internal int PendingDropCount => Volatile.Read(ref droppedCount);

    /// <summary>
    /// Subscribes to a stream. On a socket that carries every subscription, it sends the subscribe
    /// message now when the socket is open, and with the others whenever a socket opens; with a
    /// socket per stream, it opens the stream's socket. Subscribing to a stream twice does nothing.
    /// </summary>
    /// <param name="stream">The stream.</param>
    /// <param name="cancellationToken">
    /// Cancels sending the subscribe message; a subscribe canceled before its message is sent is
    /// not recorded, so calling it again subscribes.
    /// </param>
    /// <returns>A task that completes once the subscription is sent, or will be when a socket opens.</returns>
    /// <exception cref="ObjectDisposedException">The connection was disposed.</exception>
    /// <exception cref="OperationCanceledException">
    /// <paramref name="cancellationToken"/> was canceled before the message was sent.
    /// </exception>
    public async Task SubscribeAsync(StreamName stream, CancellationToken cancellationToken = default) {
        ArgumentNullException.ThrowIfNull(stream);

        if (Mode == MultiplexMode.PerStream) {
            lock (gate) {
                ObjectDisposedException.ThrowIf(disposed, this);

                if (!subscriptions.Contains(stream)) {
                    subscriptions.Add(stream);
                    var stop = CancellationTokenSource.CreateLinkedTokenSource(stopSource.Token);
                    streamLoops[stream] = (stop, Task.Run(() => RunAsync(stream, stop.Token), CancellationToken.None));
                }
            }

            return;
        }

        // The send gate is held from the change to the send, so the server gets the messages in the
        // order the subscriptions changed, and a canceled send is undone before anyone else changes them.
        await sendGate.WaitAsync(cancellationToken).ConfigureAwait(false);

        try {
            IStreamingSession? session;
            bool wasEnded;

            lock (gate) {
                ObjectDisposedException.ThrowIf(disposed, this);

                if (subscriptions.Contains(stream)) {
                    return;
                }

                subscriptions.Add(stream);
                wasEnded = endedStreams.Remove(stream);
                session = currentSession;
            }

            if (session is not null) {
                try {
                    await SendAsync(session, stream.ToMessage(Subscribe), cancellationToken).ConfigureAwait(false);
                } catch (OperationCanceledException) {
                    lock (gate) {
                        subscriptions.Remove(stream);

                        if (wasEnded) {
                            endedStreams.Add(stream);
                        }
                    }

                    throw;
                }
            }
        } finally {
            sendGate.Release();
        }
    }

    /// <summary>
    /// Unsubscribes from a stream: sends the unsubscribe message on a socket that carries every
    /// subscription, or closes the stream's own socket. On the shared socket, an event that names
    /// only the stream and arrives later (sent before the server read the message) is dropped.
    /// Unsubscribing from a stream the connection is not subscribed to does nothing.
    /// </summary>
    /// <param name="stream">The stream.</param>
    /// <param name="cancellationToken">
    /// Cancels sending the unsubscribe message; an unsubscribe canceled before its message is sent
    /// leaves the stream subscribed.
    /// </param>
    /// <returns>A task that completes once the subscription has ended.</returns>
    /// <exception cref="ObjectDisposedException">The connection was disposed.</exception>
    /// <exception cref="OperationCanceledException">
    /// <paramref name="cancellationToken"/> was canceled before the message was sent.
    /// </exception>
    public async Task UnsubscribeAsync(StreamName stream, CancellationToken cancellationToken = default) {
        ArgumentNullException.ThrowIfNull(stream);

        if (Mode == MultiplexMode.PerStream) {
            await UnsubscribePerStreamAsync(stream).ConfigureAwait(false);

            return;
        }

        // Held from the change to the send, as in SubscribeAsync.
        await sendGate.WaitAsync(cancellationToken).ConfigureAwait(false);

        try {
            IStreamingSession? session;
            int index;

            lock (gate) {
                ObjectDisposedException.ThrowIf(disposed, this);
                index = subscriptions.IndexOf(stream);

                if (index < 0) {
                    return;
                }

                subscriptions.RemoveAt(index);
                // A subscribed stream is never in endedStreams, so the undo below removes it again.
                endedStreams.Add(stream);
                session = currentSession;
            }

            if (session is not null) {
                try {
                    await SendAsync(session, stream.ToMessage(Unsubscribe), cancellationToken).ConfigureAwait(false);
                } catch (OperationCanceledException) {
                    // Nobody else changed the subscriptions while the send gate was held, so the
                    // stream goes back where it was.
                    lock (gate) {
                        subscriptions.Insert(index, stream);
                        endedStreams.Remove(stream);
                    }

                    throw;
                }
            }
        } finally {
            sendGate.Release();
        }
    }

    /// <summary>
    /// Reads the connection's events as they come, in order: the server's events and the
    /// connection's own (<see cref="ConnectedEvent"/>, <see cref="DisconnectedEvent"/>,
    /// <see cref="EventsDroppedEvent"/>). One reader at a time.
    /// </summary>
    /// <param name="cancellationToken">Stops reading; the connection stays open.</param>
    /// <returns>
    /// The events. The enumeration ends when the connection is disposed, and throws a
    /// <see cref="MastodonUnauthorizedException"/> when the server refused the access token.
    /// </returns>
    /// <exception cref="InvalidOperationException">Another reader is reading.</exception>
    /// <exception cref="MastodonUnauthorizedException">
    /// The server answered a handshake with 401: the token is missing, expired or revoked.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// No socket can be opened with the connection's settings, which no retry would change (a
    /// <see cref="StreamingOptions.ConfigureWebSocket"/> that sets something the socket refuses).
    /// </exception>
    public async IAsyncEnumerable<StreamEvent> ReadEventsAsync(
        [EnumeratorCancellation] CancellationToken cancellationToken = default) {
        if (Interlocked.CompareExchange(ref reading, 1, 0) != 0) {
            throw new InvalidOperationException("Another reader is already reading this connection's events.");
        }

        try {
            var reader = channel.Reader;

            while (await reader.WaitToReadAsync(cancellationToken).ConfigureAwait(false)) {
                while (reader.TryRead(out var streamEvent)) {
                    if (TakeDropped() is { } dropped) {
                        yield return dropped;
                    }

                    yield return streamEvent;
                }
            }

            if (TakeDropped() is { } lastDropped) {
                yield return lastDropped;
            }

            if (Volatile.Read(ref terminalException) is { } terminal) {
                ExceptionDispatchInfo.Throw(terminal);
            }
        } finally {
            Volatile.Write(ref reading, 0);
        }
    }

    /// <summary>
    /// Closes every socket; the reader receives the events already buffered, and then its
    /// enumeration ends.
    /// </summary>
    /// <returns>A task that completes once every socket is closed.</returns>
    public async ValueTask DisposeAsync() {
        List<Task> loops;

        lock (gate) {
            if (disposed) {
                return;
            }

            disposed = true;
            loops = [.. streamLoops.Values.Select(loop => loop.Loop), .. stoppingLoops];

            if (multiplexedLoop is not null) {
                loops.Add(multiplexedLoop);
            }
        }

        await stopSource.CancelAsync().ConfigureAwait(false);
        await Task.WhenAll(loops).ConfigureAwait(false);
        channel.Writer.TryComplete();

        lock (gate) {
            foreach (var (stop, _) in streamLoops.Values) {
                stop.Dispose();
            }

            streamLoops.Clear();
        }

        // stopSource and sendGate are not disposed: a SubscribeAsync or UnsubscribeAsync that began
        // before the dispose may still be sending through sendGate, and neither holds anything that
        // needs disposing (no timer, and sendGate's wait handle is never asked for).
    }

    /// <summary>Opens the socket that carries every subscription, when there is one.</summary>
    internal void Start() {
        if (Mode != MultiplexMode.PerStream) {
            lock (gate) {
                multiplexedLoop = Task.Run(() => RunAsync(stream: null, stopSource.Token), CancellationToken.None);
            }
        }
    }

    private EventsDroppedEvent? TakeDropped() {
        var dropped = Interlocked.Exchange(ref droppedCount, 0);

        return dropped > 0 ? new EventsDroppedEvent(dropped) : null;
    }

    private async Task UnsubscribePerStreamAsync(StreamName stream) {
        (CancellationTokenSource Stop, Task Loop) loop;

        lock (gate) {
            ObjectDisposedException.ThrowIf(disposed, this);

            if (!subscriptions.Remove(stream) || !streamLoops.Remove(stream, out loop)) {
                return;
            }

            stoppingLoops.Add(loop.Loop);
        }

        try {
            await StopLoopAsync(loop.Stop, loop.Loop).ConfigureAwait(false);
        } finally {
            lock (gate) {
                stoppingLoops.Remove(loop.Loop);
            }
        }
    }

    private static async Task StopLoopAsync(CancellationTokenSource stop, Task loop) {
        await stop.CancelAsync().ConfigureAwait(false);
        await loop.ConfigureAwait(false);
        stop.Dispose();
    }

    // Keeps one socket open, for one stream or (stream null) for every subscription, until the
    // token is canceled or the server refuses the token. Never throws. It runs on the thread pool
    // (Task.Run), never on a caller's synchronization context.
    private async Task RunAsync(StreamName? stream, CancellationToken stopToken) {
        var backoff = new ReconnectBackoff(options.MaxReconnectDelay, random);
        IReadOnlyList<string> socketStreams = stream?.ToWireNames() ?? [];
        var url = BuildUrl(stream);
        IReadOnlyList<string> subprotocols =
            accessToken is not null && !options.TokenInQuery ? [accessToken] : [];
        var hasConnected = false;
        DateTimeOffset? disconnectedAt = null;
        DateTimeOffset? lastEventAt = null;

        while (!stopToken.IsCancellationRequested) {
            Exception? failure = null;
            Exception? sendFailure = null;
            DateTimeOffset? connectedAt = null;

            try {
                LogConnecting(streamingUri.Host);
                var session = await transport.ConnectAsync(url, subprotocols, stopToken).ConfigureAwait(false);
                // Canceled to drop the shared socket when a message could not be sent on it.
                using var sessionStop = CancellationTokenSource.CreateLinkedTokenSource(stopToken);

                await using (session.ConfigureAwait(false)) {
                    try {
                        if (stream is null) {
                            await OpenMultiplexedAsync(session, sessionStop, stopToken).ConfigureAwait(false);
                        }

                        // Every time is taken before the reader can see the event, so a test that moves the
                        // clock on an event never races the time read for it.
                        connectedAt = timeProvider.GetUtcNow();
                        LogConnected(streamingUri.Host);
                        Write(new ConnectedEvent(hasConnected, disconnectedAt, lastEventAt, socketStreams));
                        hasConnected = true;

                        while (await session.ReceiveAsync(sessionStop.Token).ConfigureAwait(false) is { } frame) {
                            lastEventAt = timeProvider.GetUtcNow();
                            var streamEvent = frame.Event ?? parser.Parse(frame.Text ?? string.Empty);

                            if (stream is not null || !IsFromEndedStream(streamEvent)) {
                                Write(streamEvent);
                            }
                        }
                    } finally {
                        if (stream is null) {
                            lock (gate) {
                                if (currentSession == session) {
                                    currentSession = null;
                                    currentSessionStop = null;
                                }

                                sendFailure = currentSessionFailure;
                                currentSessionFailure = null;
                            }
                        }
                    }
                }
            } catch (OperationCanceledException) when (stopToken.IsCancellationRequested) {
                return;
            } catch (StreamingConnectException exception) when (exception.StatusCode == 401) {
                LogUnauthorized(streamingUri.Host);
                Fail(new MastodonUnauthorizedException(
                    error: null, "The streaming server refused the access token.", rateLimit: null));

                return;
            } catch (ArgumentException exception) {
                // A setting no retry can fix, such as an access token the Sec-WebSocket-Protocol
                // header cannot carry: retrying forever would only log it forever.
                LogCannotConnect(streamingUri.Host, exception);
                Fail(exception);

                return;
            } catch (Exception exception) {
                // A socket dropped for a failed send reports that failure, not the canceled receive.
                failure = sendFailure ?? exception;
            }

            if (stopToken.IsCancellationRequested) {
                return;
            }

            var now = timeProvider.GetUtcNow();

            if (connectedAt is { } since) {
                disconnectedAt = now;

                if (now - since >= ReconnectBackoff.ResetAfter) {
                    backoff.Reset();
                }
            }

            var delay = backoff.Next();
            // The wait starts before the reader hears of it, so a test that moves the clock on the
            // DisconnectedEvent moves this wait too.
            var wait = Task.Delay(delay, timeProvider, stopToken);
            LogDisconnected(streamingUri.Host, delay, failure);
            Write(new DisconnectedEvent(failure, delay, socketStreams));

            try {
                await wait.ConfigureAwait(false);
            } catch (OperationCanceledException) {
                return;
            }
        }
    }

    // Publishes the session for SubscribeAsync and sends it every subscription. The send gate is
    // taken first, so a subscribe or unsubscribe that sees the new session sends after these.
    private async Task OpenMultiplexedAsync(
        IStreamingSession session, CancellationTokenSource sessionStop, CancellationToken stopToken) {
        await sendGate.WaitAsync(stopToken).ConfigureAwait(false);

        try {
            List<StreamName> streams;

            lock (gate) {
                currentSession = session;
                currentSessionStop = sessionStop;
                currentSessionFailure = null;
                streams = [.. subscriptions];
            }

            foreach (var stream in streams) {
                await session.SendTextAsync(stream.ToMessage(Subscribe), stopToken).ConfigureAwait(false);
            }
        } finally {
            sendGate.Release();
        }
    }

    // Sends a message on the shared socket; the caller holds the send gate. A send the caller
    // canceled throws, for the caller to undo its change. Any other failure drops the socket, whose
    // loop reconnects and sends every subscription again, so the change stands.
    private async Task SendAsync(IStreamingSession session, string message, CancellationToken cancellationToken) {
        try {
            await session.SendTextAsync(message, cancellationToken).ConfigureAwait(false);
        } catch (Exception exception) when (exception is not OperationCanceledException
            || !cancellationToken.IsCancellationRequested) {
            LogSendFailed(exception);
            CancellationTokenSource? sessionStop = null;

            lock (gate) {
                if (currentSession == session) {
                    currentSessionFailure = exception;
                    sessionStop = currentSessionStop;
                }
            }

            try {
                await (sessionStop?.CancelAsync() ?? Task.CompletedTask).ConfigureAwait(false);
            } catch (ObjectDisposedException) {
                // The socket closed on its own in the meantime, and its loop is already reconnecting.
            }
        }
    }

    private void Write(StreamEvent streamEvent) => channel.Writer.TryWrite(streamEvent);

    // Whether an event on the shared socket names a stream unsubscribed from, and no stream still
    // subscribed to. An event that names no stream is always kept. A hashtag is matched in any
    // letter case, as the server matches it.
    private bool IsFromEndedStream(StreamEvent streamEvent) {
        if (streamEvent.Streams.Count == 0) {
            return false;
        }

        lock (gate) {
            return endedStreams.Count > 0
                && endedStreams.Any(ended => Names(ended, streamEvent.Streams))
                && !subscriptions.Any(subscribed => Names(subscribed, streamEvent.Streams));
        }

        static bool Names(StreamName stream, IReadOnlyList<string> streams) =>
            stream.ToWireNames().SequenceEqual(streams, StringComparer.OrdinalIgnoreCase);
    }

    private void Fail(Exception exception) {
        Interlocked.CompareExchange(ref terminalException, exception, null);
        stopSource.Cancel();
        channel.Writer.TryComplete();
    }

    private Uri BuildUrl(StreamName? stream) {
        var query = stream?.ToQuery();

        if (accessToken is not null && options.TokenInQuery) {
            var token = "access_token=" + Uri.EscapeDataString(accessToken);
            query = query is null ? token : query + "&" + token;
        }

        return query is null ? streamingUri : new UriBuilder(streamingUri) { Query = query }.Uri;
    }

    [LoggerMessage(Level = LogLevel.Debug, Message = "Opening a streaming socket on {Host}")]
    private partial void LogConnecting(string host);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Opened a streaming socket on {Host}")]
    private partial void LogConnected(string host);

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "The streaming socket on {Host} dropped or could not be opened; trying again in {Delay}")]
    private partial void LogDisconnected(string host, TimeSpan delay, Exception? exception);

    [LoggerMessage(
        Level = LogLevel.Warning, Message = "The streaming socket on {Host} cannot be opened with these settings")]
    private partial void LogCannotConnect(string host, Exception exception);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The streaming server on {Host} refused the access token")]
    private partial void LogUnauthorized(string host);

    [LoggerMessage(
        Level = LogLevel.Debug,
        Message = "Could not send a streaming subscription; dropping the socket, which sends it again on reconnect")]
    private partial void LogSendFailed(Exception exception);
}
