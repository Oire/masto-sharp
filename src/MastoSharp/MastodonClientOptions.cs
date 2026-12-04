using Microsoft.Extensions.Logging;
using Oire.MastoSharp.Servers;

namespace Oire.MastoSharp;

/// <summary>
/// Options shared by <see cref="MastodonClient"/> and the other entry points of the library: the
/// <see cref="System.Net.Http.HttpClient"/> to send requests through, the <c>User-Agent</c>, the
/// timeouts, the clock and the logger.
/// </summary>
public sealed record MastodonClientOptions {
    /// <summary>
    /// Gets the caller's <see cref="System.Net.Http.HttpClient"/>, or <see langword="null"/> (the
    /// default) to use one process-wide client the library creates on first use and never
    /// disposes, so that no number of clients exhausts sockets. The library never disposes a
    /// caller's client and never changes it: the access token goes on each request, never in its
    /// default headers.
    /// </summary>
    /// <remarks>
    /// Set <see cref="System.Net.Http.HttpClient.Timeout"/> to
    /// <see cref="Timeout.InfiniteTimeSpan"/> on a client given here, because the library applies
    /// <see cref="RequestTimeout"/> and <see cref="UploadTimeout"/> itself and the default
    /// 100 seconds would cut a long upload short; and give its handler
    /// <c>AutomaticDecompression = DecompressionMethods.All</c>, as the library's own client has.
    /// </remarks>
    public HttpClient? HttpClient { get; init; }

    /// <summary>
    /// Gets the <c>User-Agent</c> header sent with every request. The default is
    /// <see cref="MastoSharpInfo.UserAgent"/>; an application puts its own product token first,
    /// for example <c>MyApp/1.2 Oire.MastoSharp/1.0.0</c>.
    /// </summary>
    public string UserAgent { get; init; } = MastoSharpInfo.UserAgent;

    /// <summary>
    /// Gets how long one request may take, from sending it to reading the whole response. The
    /// default is 30 seconds. A request that takes longer fails with a
    /// <see cref="MastodonConnectionException"/>.
    /// </summary>
    public TimeSpan RequestTimeout { get; init; } = TimeSpan.FromSeconds(30);

    /// <summary>
    /// Gets how long one upload (media, profile images) may take. The default is 10 minutes.
    /// </summary>
    public TimeSpan UploadTimeout { get; init; } = TimeSpan.FromMinutes(10);

    /// <summary>
    /// Gets whether every media upload must carry a description (alt text). The default is
    /// <see langword="false"/>. When it is <see langword="true"/>, an upload whose
    /// <see cref="Api.MediaUpload.Description"/> is <see langword="null"/>, empty or white space
    /// throws an <see cref="ArgumentException"/> before a byte is sent, whatever the media type,
    /// since a description serves a blind reader of an image and a deaf one of a video or an
    /// audio track alike; and <see cref="Api.MediaApi.UpdateAsync"/> refuses to clear a
    /// description the same way.
    /// </summary>
    /// <remarks>
    /// A safety net, not a user interface: an application asks for the description in its own
    /// interface, in the user's language, before it uploads, and sets this option only to make
    /// sure nothing slips through.
    /// </remarks>
    public bool RequireMediaDescriptions { get; init; }

    /// <summary>
    /// Gets the clock every delay and every time calculation uses (timeouts, media polling,
    /// rate-limit delays). The default is <see cref="TimeProvider.System"/>; tests pass a fake one.
    /// </summary>
    public TimeProvider TimeProvider { get; init; } = TimeProvider.System;

    /// <summary>
    /// Gets the logger factory for the library's diagnostic messages, or <see langword="null"/>
    /// (the default) to log nothing. An access token, a client secret, a PKCE verifier or an
    /// authorization code never appears in a log message.
    /// </summary>
    public ILoggerFactory? LoggerFactory { get; init; }

    /// <summary>
    /// Gets the server a <see cref="MastodonClient"/> talks to, as <see cref="ServerDetector"/> gave
    /// it (kept from an earlier detection, say), or <see langword="null"/> (the default) to let the
    /// client detect it once, on the first call that needs it. Members whose request differs
    /// between servers read it through <see cref="MastodonClient.GetServerAsync"/>. The other entry
    /// points ignore it.
    /// </summary>
    public ServerInfo? Server { get; init; }
}
