using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Oire.MastoSharp.Auth;

/// <summary>
/// Receives the redirect of a sign-in on this machine (RFC 8252's loopback redirect): it listens
/// on <c>127.0.0.1</c> on a free port, answers the browser with a page, and returns the
/// authorization code. It needs no URL reservation and no administrator rights, on every platform.
/// </summary>
/// <remarks>
/// <para>
/// The order: <see cref="Start"/>; register the app with <see cref="RedirectUri"/> (which includes
/// the port, so an app per sign-in is the usual way); create the authorization request with it;
/// open the request's address in the browser; then <see cref="WaitForCodeAsync"/>.
/// </para>
/// <para>
/// Browsers open idle connections ahead of time that never send anything, so each connection is
/// handled on its own, with ten seconds to send its request, and an idle one never holds up the
/// real redirect. Anything but a GET to the listener's path (a browser's <c>/favicon.ico</c>) is
/// answered 404 and ignored, and a redirect whose state is not the sign-in's (a stale tab of an
/// earlier sign-in) is answered with <see cref="ErrorHtml"/> and ignored. The code never appears
/// in a log message.
/// </para>
/// </remarks>
public sealed partial class LoopbackRedirectListener: IAsyncDisposable {
    private const int MaxRequestHeadBytes = 16 * 1024;
    private static readonly TimeSpan RequestHeadTimeout = TimeSpan.FromSeconds(10);

    private readonly TimeProvider timeProvider;
    private readonly ILogger logger;
    private TcpListener? listener;
    private string path = "/callback";
    private Uri? redirectUri;
    private bool disposed;

    /// <summary>Initializes a listener; <see cref="Start"/> starts it.</summary>
    /// <param name="options">
    /// The options, of which the listener uses the logger factory and the clock, or
    /// <see langword="null"/> for the defaults.
    /// </param>
    public LoopbackRedirectListener(MastodonClientOptions? options = null) {
        timeProvider = options?.TimeProvider ?? TimeProvider.System;
        logger = options?.LoggerFactory?.CreateLogger<LoopbackRedirectListener>()
            ?? NullLogger<LoopbackRedirectListener>.Instance;
    }

    /// <summary>
    /// Gets the page the browser shows when the sign-in worked: a complete HTML document. The
    /// default is a short English page with <c>lang="en"</c>, a title and a heading saying that
    /// the user is signed in and can close the window; an app gives its own, in its user's language.
    /// </summary>
    public string SuccessHtml { get; init; } = """
        <!DOCTYPE html>
        <html lang="en">
        <head>
        <meta charset="utf-8">
        <title>Signed in</title>
        </head>
        <body>
        <h1>You are signed in</h1>
        <p>You can close this window and go back to the app.</p>
        </body>
        </html>
        """;

    /// <summary>
    /// Gets the page the browser shows when the sign-in did not work (the user refused, or the
    /// redirect was not valid): a complete HTML document. The default is a short English page
    /// with <c>lang="en"</c>, a title and a heading saying so; an app gives its own, in its user's
    /// language.
    /// </summary>
    public string ErrorHtml { get; init; } = """
        <!DOCTYPE html>
        <html lang="en">
        <head>
        <meta charset="utf-8">
        <title>Sign-in failed</title>
        </head>
        <body>
        <h1>The sign-in did not complete</h1>
        <p>You can close this window and go back to the app to try again.</p>
        </body>
        </html>
        """;

    /// <summary>
    /// Gets the address the server redirects to: <c>http://127.0.0.1:&lt;port&gt;</c> and the
    /// path given to <see cref="Start"/>. Register the app with it, and create the authorization
    /// request with it.
    /// </summary>
    /// <exception cref="InvalidOperationException">The listener has not started.</exception>
    public Uri RedirectUri =>
        redirectUri ?? throw new InvalidOperationException("Call Start before reading RedirectUri.");

    /// <summary>Starts listening on <c>127.0.0.1</c>, on a free port the system picks.</summary>
    /// <param name="path">The redirect's path, which starts with a slash. The default is <c>/callback</c>.</param>
    /// <exception cref="ArgumentException"><paramref name="path"/> does not start with a slash, or has a query.</exception>
    /// <exception cref="InvalidOperationException">The listener has already started.</exception>
    /// <exception cref="ObjectDisposedException">The listener was disposed.</exception>
    public void Start(string path = "/callback") {
        ArgumentException.ThrowIfNullOrEmpty(path);
        ObjectDisposedException.ThrowIf(disposed, this);

        if (path[0] != '/' || path.Contains('?', StringComparison.Ordinal) || path.Contains('#', StringComparison.Ordinal)) {
            throw new ArgumentException("The path must start with a slash and have no query or fragment.", nameof(path));
        }

        if (listener is not null) {
            throw new InvalidOperationException("The listener has already started.");
        }

        var tcpListener = new TcpListener(IPAddress.Loopback, 0);
        tcpListener.Start();

        var port = ((IPEndPoint)tcpListener.LocalEndpoint).Port;
        listener = tcpListener;
        this.path = path;
        redirectUri = new Uri(string.Create(CultureInfo.InvariantCulture, $"http://127.0.0.1:{port}{path}"));

        LogStarted(port);
    }

    /// <summary>
    /// Waits for the redirect, answers the browser with <see cref="SuccessHtml"/> or
    /// <see cref="ErrorHtml"/>, and returns the authorization code, to pass to
    /// <see cref="MastodonAuthorization.ExchangeCodeAsync"/>.
    /// </summary>
    /// <param name="expectedState">The request's <see cref="AuthorizationRequest.State"/>, which the redirect must carry.</param>
    /// <param name="cancellationToken">Cancels the wait, for a user who gives up.</param>
    /// <returns>The authorization code.</returns>
    /// <exception cref="OAuthAuthorizationException">
    /// The user refused (<c>access_denied</c>), the server sent another error, or the redirect
    /// carries no code. Only a redirect with <paramref name="expectedState"/> ends the wait: one
    /// with another state, or none, is answered with <see cref="ErrorHtml"/> and the wait goes on.
    /// </exception>
    /// <exception cref="InvalidOperationException">The listener has not started.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was canceled.</exception>
    public async Task<string> WaitForCodeAsync(string expectedState, CancellationToken cancellationToken = default) {
        ArgumentException.ThrowIfNullOrEmpty(expectedState);
        ObjectDisposedException.ThrowIf(disposed, this);

        var tcpListener = listener ?? throw new InvalidOperationException("Call Start before WaitForCodeAsync.");
        var outcome = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        var connections = new List<Task>();
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var accepting = AcceptAsync(tcpListener, expectedState, outcome, connections, stop.Token);

        try {
            return await outcome.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
        } finally {
            await stop.CancelAsync().ConfigureAwait(false);
            await accepting.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);

            Task[] pending;

            lock (connections) {
                pending = [.. connections];
            }

            await Task.WhenAll(pending).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }
    }

    /// <summary>Stops listening. A wait in progress fails.</summary>
    /// <returns>A completed task.</returns>
    public ValueTask DisposeAsync() {
        if (!disposed) {
            disposed = true;
            listener?.Dispose();
        }

        return ValueTask.CompletedTask;
    }

    private async Task AcceptAsync(
        TcpListener tcpListener, string expectedState, TaskCompletionSource<string> outcome, List<Task> connections,
        CancellationToken stopToken) {
        try {
            while (!stopToken.IsCancellationRequested) {
                var client = await tcpListener.AcceptTcpClientAsync(stopToken).ConfigureAwait(false);
                var connection = HandleAsync(client, expectedState, outcome, stopToken);

                lock (connections) {
                    connections.Add(connection);
                }
            }
        } catch (OperationCanceledException) when (stopToken.IsCancellationRequested) {
            // The wait is over.
        } catch (Exception exception) when (exception is SocketException or ObjectDisposedException) {
            outcome.TrySetException(exception);
        }
    }

    private async Task HandleAsync(
        TcpClient client, string expectedState, TaskCompletionSource<string> outcome, CancellationToken stopToken) {
        using (client) {
            try {
                var stream = client.GetStream();
                var requestLine = await ReadRequestLineAsync(stream, stopToken).ConfigureAwait(false);

                if (requestLine is null) {
                    return;
                }

                var (method, target) = requestLine.Value;
                var queryStart = target.IndexOf('?', StringComparison.Ordinal);
                var requestPath = queryStart < 0 ? target : target[..queryStart];

                if (!string.Equals(method, "GET", StringComparison.Ordinal)
                    || !string.Equals(requestPath, path, StringComparison.Ordinal)) {
                    LogNotFound(method, requestPath);
                    await WriteResponseAsync(stream, HttpStatusCode.NotFound, html: null, stopToken).ConfigureAwait(false);

                    return;
                }

                var query = queryStart < 0 ? string.Empty : target[(queryStart + 1)..];

                if (!OAuthRedirect.StateMatches(query, expectedState)) {
                    // Not this sign-in's redirect (a stale tab of an earlier one, or another page or
                    // process on this machine): it is refused, and cannot end the wait.
                    LogStateMismatch();
                    await TryWriteResponseAsync(stream, HttpStatusCode.BadRequest, ErrorHtml, stopToken)
                        .ConfigureAwait(false);

                    return;
                }

                string code;

                try {
                    code = OAuthRedirect.ReadCode(query, expectedState);
                } catch (OAuthAuthorizationException exception) {
                    LogRefused(exception.Error);
                    await TryWriteResponseAsync(stream, HttpStatusCode.BadRequest, ErrorHtml, stopToken).ConfigureAwait(false);
                    outcome.TrySetException(exception);

                    return;
                }

                LogReceived();
                await TryWriteResponseAsync(stream, HttpStatusCode.OK, SuccessHtml, stopToken).ConfigureAwait(false);
                outcome.TrySetResult(code);
            } catch (Exception exception) when (exception is IOException or SocketException or OperationCanceledException) {
                // A browser that closed its connection, or an idle one cut off: the wait goes on.
            }
        }
    }

    // Reads the request's head, within RequestHeadTimeout, and returns its method and target; null
    // when the connection closed, sent too much, or took too long.
    private async Task<(string Method, string Target)?> ReadRequestLineAsync(NetworkStream stream, CancellationToken stopToken) {
        using var timeout = new CancellationTokenSource(RequestHeadTimeout, timeProvider);
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(stopToken, timeout.Token);
        var buffer = new byte[MaxRequestHeadBytes];
        var length = 0;

        try {
            while (length < buffer.Length) {
                var read = await stream.ReadAsync(buffer.AsMemory(length), linked.Token).ConfigureAwait(false);

                if (read == 0) {
                    return null;
                }

                length += read;

                if (buffer.AsSpan(0, length).IndexOf("\r\n\r\n"u8) >= 0) {
                    var head = Encoding.Latin1.GetString(buffer, 0, length);
                    var parts = head[..head.IndexOf("\r\n", StringComparison.Ordinal)].Split(' ');

                    return parts.Length == 3 ? (parts[0], parts[1]) : null;
                }
            }
        } catch (OperationCanceledException) when (timeout.IsCancellationRequested && !stopToken.IsCancellationRequested) {
            LogIdleConnectionClosed();
        }

        return null;
    }

    private static async Task TryWriteResponseAsync(
        NetworkStream stream, HttpStatusCode status, string html, CancellationToken stopToken) {
        try {
            await WriteResponseAsync(stream, status, html, stopToken).ConfigureAwait(false);
        } catch (Exception exception) when (exception is IOException or SocketException or OperationCanceledException) {
            // The browser went away; the outcome stands.
        }
    }

    private static async Task WriteResponseAsync(
        NetworkStream stream, HttpStatusCode status, string? html, CancellationToken stopToken) {
        var body = html is null ? [] : Encoding.UTF8.GetBytes(html);
        var reason = status switch {
            HttpStatusCode.OK => "OK",
            HttpStatusCode.BadRequest => "Bad Request",
            _ => "Not Found",
        };
        var head = string.Create(
            CultureInfo.InvariantCulture,
            $"HTTP/1.1 {(int)status} {reason}\r\nContent-Type: text/html; charset=utf-8\r\nContent-Length: {body.Length}\r\nCache-Control: no-store\r\nConnection: close\r\n\r\n");

        await stream.WriteAsync(Encoding.ASCII.GetBytes(head), stopToken).ConfigureAwait(false);
        await stream.WriteAsync(body, stopToken).ConfigureAwait(false);
        await stream.FlushAsync(stopToken).ConfigureAwait(false);
        stream.Socket.Shutdown(SocketShutdown.Send);
    }

    [LoggerMessage(Level = LogLevel.Debug, Message = "Listening for the sign-in redirect on 127.0.0.1 port {Port}")]
    private partial void LogStarted(int port);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Answered {Method} {Path} with 404")]
    private partial void LogNotFound(string method, string path);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Received the sign-in redirect with a code")]
    private partial void LogReceived();

    [LoggerMessage(Level = LogLevel.Debug, Message = "Received a sign-in redirect that does not authorize: {Error}")]
    private partial void LogRefused(string? error);

    [LoggerMessage(
        Level = LogLevel.Debug,
        Message = "Refused a sign-in redirect whose state is not this sign-in's; still waiting")]
    private partial void LogStateMismatch();

    [LoggerMessage(Level = LogLevel.Debug, Message = "Closed a connection that sent no request in time")]
    private partial void LogIdleConnectionClosed();
}
