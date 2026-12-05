using System.Net;

namespace Oire.MastoSharp.Http;

/// <summary>
/// The one process-wide <see cref="HttpClient"/> that <see cref="MastodonClient"/>,
/// sign-in and server detection share when the caller gives none. It is created on first use and
/// never disposed, so no number of clients exhausts sockets, and its pooled connections are
/// renewed every five minutes, so a server's DNS change is noticed.
/// </summary>
internal static class DefaultHttpClient {
    private static readonly Lazy<HttpClient> SharedClient = new(Create, LazyThreadSafetyMode.ExecutionAndPublication);

    public static HttpClient Instance => SharedClient.Value;

    private static HttpClient Create() {
        var handler = new SocketsHttpHandler {
            PooledConnectionLifetime = TimeSpan.FromMinutes(5),
            AutomaticDecompression = DecompressionMethods.All,
        };

        // The library applies its own timeouts per request (MastodonClientOptions.RequestTimeout
        // and UploadTimeout), so the client's own must never cut one short.
        return new HttpClient(handler, disposeHandler: true) { Timeout = Timeout.InfiniteTimeSpan };
    }
}
