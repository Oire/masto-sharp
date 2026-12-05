using Oire.MastoSharp.Models;
using Oire.MastoSharp.Servers;

namespace Oire.MastoSharp.Streaming;

/// <summary>
/// Streaming: new posts, notifications, deletions and edits as they happen, over a WebSocket.
/// Reached through <see cref="MastodonClient.Streaming"/>.
/// </summary>
public sealed class StreamingApi {
    private const string StreamingPath = "/api/v1/streaming";
    private const string HealthPath = StreamingPath + "/health";

    private static readonly StreamingOptions DefaultOptions = new();

    private readonly MastodonClient client;

    internal StreamingApi(MastodonClient client) {
        this.client = client;
    }

    /// <summary>
    /// Opens a streaming connection (<c>/api/v1/streaming</c>) for the client's account, then
    /// subscribed to streams with <see cref="StreamingConnection.SubscribeAsync"/> and read with
    /// <see cref="StreamingConnection.ReadEventsAsync"/>. One connection per account is enough: one
    /// socket carries every subscription where the server allows it.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The connection opens its sockets in the background and reports them as events: a
    /// <see cref="ConnectedEvent"/> once one is open, a <see cref="DisconnectedEvent"/> when one
    /// drops or cannot be opened, after which it tries again. A handshake the server answers with
    /// 401 ends the reader's enumeration with a <see cref="MastodonUnauthorizedException"/>.
    /// </para>
    /// <para>
    /// The address is the instance's streaming address (<see cref="StreamingOptions.Instance"/>) when
    /// given, otherwise the client's <see cref="MastodonClient.BaseUri"/>, over <c>wss</c> (or
    /// <c>ws</c> for an <c>http</c> server). An <c>https</c> client always streams over <c>wss</c>,
    /// even when the instance gives a <c>ws</c> or <c>http</c> address (a Mastodon behind a
    /// TLS-terminating proxy does), so that the token never goes over plain HTTP. An instance's
    /// <c>wss</c> address on the same host and port as an <c>http</c> client is used over <c>ws</c>,
    /// since GoToSocial served over plain HTTP gives its streaming address so; any other instance
    /// address keeps its scheme. The
    /// access token goes in the <c>Sec-WebSocket-Protocol</c> header, or in the query with
    /// <see cref="StreamingOptions.TokenInQuery"/>. With <see cref="MultiplexMode.Auto"/>, the
    /// client's server decides (<see cref="MastodonClient.GetServerAsync"/>, which detects it once
    /// when it is not known yet).
    /// </para>
    /// </remarks>
    /// <param name="options">The streaming options, or <see langword="null"/> for the defaults.</param>
    /// <param name="cancellationToken">Cancels detecting the server, where that is needed.</param>
    /// <returns>The connection, which the caller disposes.</returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="options"/> has a buffer size below 1, or a delay or timeout that is not
    /// positive; or the client's access token has a character the <c>Sec-WebSocket-Protocol</c>
    /// header cannot carry (a space, a line break, a separator such as <c>=</c> or <c>/</c>) and
    /// <see cref="StreamingOptions.TokenInQuery"/> is not set.
    /// </exception>
    public async Task<StreamingConnection> ConnectAsync(
        StreamingOptions? options = null, CancellationToken cancellationToken = default) {
        options ??= DefaultOptions;
        options.Validate(nameof(options));

        if (!options.TokenInQuery && client.Http.AccessToken is { } token && !IsHeaderToken(token)) {
            // The message never repeats the token.
            throw new ArgumentException(
                "The access token has a character the Sec-WebSocket-Protocol header cannot carry (a space, a line "
                + "break or a separator such as '=' or '/'): check it for a 'Bearer ' prefix or a trailing line "
                + "break, or set StreamingOptions.TokenInQuery.",
                nameof(options));
        }

        var mode = options.Multiplex == MultiplexMode.Auto
            ? await ChooseModeAsync(cancellationToken).ConfigureAwait(false)
            : options.Multiplex;

        var connection = new StreamingConnection(
            GetStreamingUri(client.BaseUri, options.Instance), client.Http.AccessToken, mode, options,
            client.Options);
        connection.Start();

        return connection;
    }

    /// <summary>
    /// Gets whether the streaming server is up (<c>GET /api/v1/streaming/health</c>), on the
    /// instance's streaming host when <see cref="StreamingOptions.Instance"/> names one.
    /// </summary>
    /// <param name="options">
    /// The streaming options, for their <see cref="StreamingOptions.Instance"/>, or
    /// <see langword="null"/> to ask the client's <see cref="MastodonClient.BaseUri"/>.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>
    /// <see langword="true"/> when the streaming server answers with success,
    /// <see langword="false"/> when it answers with an error status.
    /// </returns>
    /// <exception cref="MastodonConnectionException">Nothing answered.</exception>
    public async Task<bool> IsHealthyAsync(
        StreamingOptions? options = null, CancellationToken cancellationToken = default) {
        var streaming = GetStreamingUri(client.BaseUri, options?.Instance);
        var uri = new UriBuilder(streaming) {
            Scheme = streaming.Scheme == "wss" ? Uri.UriSchemeHttps : Uri.UriSchemeHttp,
            Path = HealthPath,
        }.Uri;

        try {
            await client.Http.GetTextAsync(uri, "text/plain", cancellationToken).ConfigureAwait(false);

            return true;
        } catch (MastodonApiException) {
            return false;
        }
    }

    /// <summary>
    /// Gets the streaming address: the instance's streaming address when it names an absolute
    /// one, otherwise the base URI's host, with <c>ws</c> or <c>wss</c> and <c>/api/v1/streaming</c>.
    /// An <c>https</c> base URI always streams over <c>wss</c>, whatever the instance address says
    /// (a Mastodon behind a TLS-terminating proxy gives <c>ws</c>), so that the token never goes
    /// over plain HTTP. An instance address with <c>wss</c> on the same host and port as an
    /// <c>http</c> base URI is used with <c>ws</c>: GoToSocial served over plain HTTP still gives
    /// <c>wss</c> there.
    /// </summary>
    internal static Uri GetStreamingUri(Uri baseUri, Instance? instance) {
        var source = baseUri;

        if (instance?.Configuration.Urls.Streaming is { Length: > 0 } configured
            && Uri.TryCreate(configured, UriKind.Absolute, out var configuredUri)
            && configuredUri.Scheme is "wss" or "ws" or "https" or "http") {
            source = configuredUri;
        }

        var scheme = baseUri.Scheme == Uri.UriSchemeHttps
            || (source.Scheme is "wss" or "https" && !IsPlainHttpServersOwnHost(baseUri, source))
                ? "wss"
                : "ws";

        return new UriBuilder(scheme, source.Host, source.IsDefaultPort ? -1 : source.Port, StreamingPath).Uri;
    }

    // An HTTP token (RFC 9110's tchar), which is what a WebSocket subprotocol must be.
    private static bool IsHeaderToken(string value) =>
        value.Length > 0
        && value.All(character => char.IsAsciiLetterOrDigit(character) || "!#$%&'*+-.^_`|~".Contains(character));

    // GoToSocial over plain HTTP (GTS_PROTOCOL=http, which it allows for testing) gives its
    // streaming address as wss:// on its own host and port, where nothing speaks TLS.
    private static bool IsPlainHttpServersOwnHost(Uri baseUri, Uri streaming) =>
        baseUri.Scheme == Uri.UriSchemeHttp
        && streaming.Scheme == "wss"
        && string.Equals(streaming.Host, baseUri.Host, StringComparison.OrdinalIgnoreCase)
        && streaming.Port == baseUri.Port;

    // Streaming reports its own connection failures; a server it cannot name is multiplexed, as an
    // unknown one would be.
    private async Task<MultiplexMode> ChooseModeAsync(CancellationToken cancellationToken) =>
        await client.TryGetServerAsync("streaming with one socket for every stream", cancellationToken)
            .ConfigureAwait(false) is { } server
        && ServerFeatures.Get(server, ServerFeature.StreamingMultiplex) == FeatureSupport.Unsupported
            ? MultiplexMode.PerStream
            : MultiplexMode.Multiplexed;
}
