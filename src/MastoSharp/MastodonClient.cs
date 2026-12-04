using Oire.MastoSharp.Api;
using Oire.MastoSharp.Http;

namespace Oire.MastoSharp;

/// <summary>
/// A client for one Mastodon-compatible server, acting as one account (or anonymously). It is
/// safe to call from several threads at once, and it is not disposable: without a caller's
/// <see cref="HttpClient"/> it shares one process-wide client with every other instance.
/// </summary>
/// <remarks>
/// A client never changes its access token: another account is another client. The token goes
/// only into the <c>Authorization</c> header of each request; it is never logged and never put
/// into a shared <see cref="HttpClient"/>'s default headers.
/// </remarks>
public sealed class MastodonClient {
    /// <summary>
    /// Initializes a client for the server at <paramref name="baseUri"/>.
    /// </summary>
    /// <param name="baseUri">
    /// The server that serves the API (<c>ServerInfo.ApiBaseUri</c> after detection). Only its
    /// scheme, host and port are kept; a path is ignored.
    /// </param>
    /// <param name="accessToken">
    /// The user's (or the app's) access token, or <see langword="null"/> to make anonymous calls,
    /// such as reading another server's public timeline or its instance document.
    /// </param>
    /// <param name="options">The options, or <see langword="null"/> for the defaults.</param>
    /// <exception cref="ArgumentException">
    /// <paramref name="baseUri"/> is not an absolute <c>http</c> or <c>https</c> URI.
    /// </exception>
    public MastodonClient(Uri baseUri, string? accessToken, MastodonClientOptions? options = null) {
        ArgumentNullException.ThrowIfNull(baseUri);

        BaseUri = NormalizeBaseUri(baseUri);
        Options = options ?? new MastodonClientOptions();
        HasAccessToken = !string.IsNullOrEmpty(accessToken);
        Http = new MastodonHttp(BaseUri, HasAccessToken ? accessToken : null, Options);
        Accounts = new AccountsApi(this);
    }

    /// <summary>
    /// Gets the accounts API: the signed-in user's own account, other accounts, and the
    /// relationships between them.
    /// </summary>
    public AccountsApi Accounts { get; }

    /// <summary>
    /// Gets the server's address: the scheme, host and port the client sends its requests to.
    /// </summary>
    public Uri BaseUri { get; }

    /// <summary>
    /// Gets whether the client has an access token. Without one, it makes anonymous calls.
    /// </summary>
    public bool HasAccessToken { get; }

    /// <summary>
    /// Gets the rate-limit headers of the latest response that carried them, success or not, or
    /// <see langword="null"/> before the first such response.
    /// </summary>
    public RateLimitStatus? LastRateLimit => Http.LastRateLimit;

    internal MastodonClientOptions Options { get; }

    internal MastodonHttp Http { get; }

    internal static Uri NormalizeBaseUri(Uri baseUri) {
        if (!baseUri.IsAbsoluteUri || (baseUri.Scheme != Uri.UriSchemeHttps && baseUri.Scheme != Uri.UriSchemeHttp)) {
            throw new ArgumentException("The server address must be an absolute http or https URI.", nameof(baseUri));
        }

        return new Uri(baseUri.GetLeftPart(UriPartial.Authority) + "/");
    }
}
