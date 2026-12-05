using System.Net;
using Oire.MastoSharp.Http;
using Oire.MastoSharp.Json;

namespace Oire.MastoSharp.Auth;

/// <summary>
/// Signing in, and signing up, through OAuth: registering an app, the authorization address (with
/// PKCE), exchanging the code for a token, the app's own token, and revoking a token. It is
/// stateless, safe to call from several threads at once, and not disposable: without a caller's
/// <see cref="HttpClient"/> it shares the library's process-wide one.
/// </summary>
/// <remarks>
/// <para>
/// A sign-in: <see cref="RegisterAppAsync"/> (once per server, or once per sign-in with a
/// <see cref="LoopbackRedirectListener"/>, whose port changes); <see cref="GetServerMetadataAsync"/>;
/// <see cref="CreateAuthorizationRequest"/>, whose <see cref="AuthorizationRequest.Url"/> opens in
/// the user's browser; the code, from <see cref="LoopbackRedirectListener.WaitForCodeAsync"/> or
/// pasted by the user and read by <see cref="ParseCode"/>; then <see cref="ExchangeCodeAsync"/>,
/// whose token goes to a <see cref="MastodonClient"/>.
/// </para>
/// <para>
/// Every request goes as a form body, as OAuth expects. A client secret, an access token, a PKCE
/// verifier or an authorization code never appears in a log message or an exception message.
/// </para>
/// </remarks>
public sealed class MastodonAuthorization {
    private const string AppsPath = "/api/v1/apps";
    private const string VerifyAppPath = "/api/v1/apps/verify_credentials";
    private const string AuthorizePath = "/oauth/authorize";
    private const string TokenPath = "/oauth/token";
    private const string RevokePath = "/oauth/revoke";
    private const string UserInfoPath = "/oauth/userinfo";
    private const string MetadataPath = "/.well-known/oauth-authorization-server";

    private readonly MastodonClientOptions options;

    /// <summary>Initializes the sign-in entry point.</summary>
    /// <param name="options">
    /// The options (the <see cref="HttpClient"/>, the <c>User-Agent</c>, the timeout, the
    /// logger), or <see langword="null"/> for the defaults.
    /// </param>
    public MastodonAuthorization(MastodonClientOptions? options = null) => this.options = options ?? new();

    /// <summary>
    /// Registers an app on a server (<c>POST /api/v1/apps</c>), which gives the client ID and
    /// secret sign-in needs.
    /// </summary>
    /// <param name="baseUri">The server's API address (<c>ServerInfo.ApiBaseUri</c> after detection).</param>
    /// <param name="parameters">The app's name, redirect URIs, scopes and website.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The registration, to keep.</returns>
    /// <exception cref="ArgumentException">No redirect URI is given.</exception>
    /// <exception cref="MastodonValidationException">The server refused a parameter, such as a redirect URI.</exception>
    /// <exception cref="MastodonException">The request failed.</exception>
    public async Task<AppRegistration> RegisterAppAsync(
        Uri baseUri, AppRegistrationParameters parameters, CancellationToken cancellationToken = default) {
        ArgumentNullException.ThrowIfNull(parameters);

        var redirectUris = parameters.RedirectUris.Select(uri => uri.OriginalString).ToArray();

        if (redirectUris.Length == 0) {
            throw new ArgumentException("An app needs at least one redirect URI.", nameof(parameters));
        }

        // One newline-separated value, which every server accepts; Mastodon 4.3 also takes an array.
        var form = new QueryBuilder()
            .Add(nameof(parameters.ClientName), parameters.ClientName)
            .Add(nameof(parameters.RedirectUris), string.Join('\n', redirectUris))
            .Add(nameof(parameters.Scopes), parameters.Scopes.IsEmpty ? null : parameters.Scopes.ToString())
            .Add(nameof(parameters.Website), parameters.Website);

        var app = await CreateHttp(baseUri)
            .SendAsync(
                HttpMethod.Post, AppsPath, query: null, form.ToFormContent(), MastodonJsonContext.Default.AppRegistration,
                cancellationToken, bodyHoldsSecrets: true)
            .ConfigureAwait(false);

        // Before Mastodon 4.3, and on other servers, the response lists neither.
        return app with {
            Scopes = app.Scopes.Count > 0 ? app.Scopes : [.. parameters.Scopes],
            RedirectUris = app.RedirectUris.Count > 0 ? app.RedirectUris : redirectUris,
        };
    }

    /// <summary>
    /// Gets the server's OAuth metadata (<c>/.well-known/oauth-authorization-server</c>), which
    /// names its endpoints and scopes and says whether it takes PKCE. Mastodon 4.3
    /// (<see cref="Servers.ServerFeature.AuthorizationServerMetadata"/>).
    /// </summary>
    /// <param name="baseUri">The server's API address.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>
    /// The metadata, or <see langword="null"/> when the server has none (before Mastodon 4.3, and
    /// other servers): it answers 404 or 410, or with something that is not the metadata.
    /// </returns>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public async Task<AuthorizationServerMetadata?> GetServerMetadataAsync(
        Uri baseUri, CancellationToken cancellationToken = default) {
        try {
            return await CreateHttp(baseUri)
                .GetAsync(MetadataPath, query: null, MastodonJsonContext.Default.AuthorizationServerMetadata, cancellationToken)
                .ConfigureAwait(false);
        } catch (MastodonApiException exception)
            when (exception.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Gone) {
            return null;
        } catch (MastodonResponseException) {
            // A web app's fallback page, say.
            return null;
        }
    }

    /// <summary>
    /// Creates an authorization: the address of the server's authorization page, with a random
    /// <c>state</c> and, where the server allows it, a PKCE challenge. Nothing is sent.
    /// </summary>
    /// <param name="baseUri">The server's API address.</param>
    /// <param name="app">The app, registered on this server.</param>
    /// <param name="redirectUri">
    /// Where the server sends the user afterwards: one of the app's redirect URIs, such as a
    /// <see cref="LoopbackRedirectListener.RedirectUri"/> or <see cref="AuthorizationRequest.OutOfBandRedirectUri"/>.
    /// </param>
    /// <param name="scopes">The scopes to ask for: the app's, or fewer.</param>
    /// <param name="metadata">
    /// The server's metadata from <see cref="GetServerMetadataAsync"/>, or <see langword="null"/>.
    /// With it, its endpoints are used (an <c>http</c> one as <c>https</c> when
    /// <paramref name="baseUri"/> is <c>https</c>), and no PKCE challenge is sent when its
    /// <see cref="AuthorizationServerMetadata.CodeChallengeMethodsSupported"/> lacks <c>S256</c>.
    /// Without it, the endpoints are <c>/oauth/authorize</c> and <c>/oauth/token</c>, and the
    /// challenge is sent (a server without PKCE ignores it).
    /// </param>
    /// <param name="parameters">
    /// Signing up instead of in (<see cref="AuthorizationParameters.Prompt"/>), an invite code, a
    /// forced sign-in and the page's language; or <see langword="null"/> for none.
    /// </param>
    /// <returns>The request, whose <see cref="AuthorizationRequest.Url"/> opens in the user's browser.</returns>
    public static AuthorizationRequest CreateAuthorizationRequest(
        Uri baseUri, AppRegistration app, Uri redirectUri, OAuthScopes scopes,
        AuthorizationServerMetadata? metadata = null, AuthorizationParameters? parameters = null) {
        ArgumentNullException.ThrowIfNull(baseUri);
        ArgumentNullException.ThrowIfNull(app);
        ArgumentNullException.ThrowIfNull(redirectUri);
        ArgumentNullException.ThrowIfNull(scopes);

        var serverUri = MastodonClient.NormalizeBaseUri(baseUri);
        var authorizeEndpoint = Endpoint(metadata?.AuthorizationEndpoint, serverUri, AuthorizePath);
        var tokenEndpoint = Endpoint(metadata?.TokenEndpoint, serverUri, TokenPath);
        var usePkce = metadata is null
            || metadata.CodeChallengeMethodsSupported.Contains(Pkce.ChallengeMethod, StringComparer.Ordinal);

        var state = Pkce.CreateState();
        var verifier = usePkce ? Pkce.CreateVerifier() : null;
        var query = new QueryBuilder()
            .Add("ResponseType", "code")
            .Add(nameof(app.ClientId), app.ClientId)
            .Add(nameof(redirectUri), redirectUri.OriginalString)
            .Add("Scope", scopes.IsEmpty ? null : scopes.ToString())
            .Add(nameof(state), state)
            .Add("CodeChallenge", verifier is null ? null : Pkce.CreateChallenge(verifier))
            .Add("CodeChallengeMethod", verifier is null ? null : Pkce.ChallengeMethod)
            .Add(nameof(AuthorizationParameters.ForceLogin), parameters?.ForceLogin == true ? true : null)
            .Add("Lang", parameters?.Language)
            .Add(nameof(AuthorizationParameters.Prompt), parameters?.Prompt?.Value)
            .Add(nameof(AuthorizationParameters.InviteCode), parameters?.InviteCode);

        var separator = string.IsNullOrEmpty(authorizeEndpoint.Query) ? "?" : "&";

        return new AuthorizationRequest {
            Url = new Uri($"{authorizeEndpoint.AbsoluteUri}{separator}{query}"),
            State = state,
            CodeVerifier = verifier,
            RedirectUri = redirectUri,
            TokenEndpoint = tokenEndpoint,
        };
    }

    /// <summary>
    /// Reads the authorization code from what the user pasted after an out-of-band sign-in: the
    /// code alone, or the whole address the browser ended on.
    /// </summary>
    /// <param name="pasted">What the user pasted; surrounding whitespace is ignored.</param>
    /// <returns>The authorization code.</returns>
    /// <exception cref="ArgumentException"><paramref name="pasted"/> is empty.</exception>
    /// <exception cref="OAuthAuthorizationException">
    /// The pasted address carries an <c>error</c> (<c>access_denied</c> when the user refused),
    /// or no code.
    /// </exception>
    public static string ParseCode(string pasted) {
        ArgumentNullException.ThrowIfNull(pasted);

        var text = pasted.Trim();

        if (text.Length == 0) {
            throw new ArgumentException("The pasted text is empty.", nameof(pasted));
        }

        var queryStart = text.IndexOf('?', StringComparison.Ordinal);

        if (queryStart < 0 && !text.Contains('=', StringComparison.Ordinal)
            && !text.Contains("://", StringComparison.Ordinal)) {
            return text;
        }

        var query = queryStart < 0 ? text : text[(queryStart + 1)..];
        var fragmentStart = query.IndexOf('#', StringComparison.Ordinal);

        return OAuthRedirect.ReadCode(fragmentStart < 0 ? query : query[..fragmentStart], expectedState: null);
    }

    /// <summary>
    /// Exchanges an authorization code for the user's access token (<c>POST /oauth/token</c>,
    /// <c>authorization_code</c>), sending the request's PKCE verifier when it has one.
    /// </summary>
    /// <param name="app">The app the request was created for.</param>
    /// <param name="request">The authorization request the code answers.</param>
    /// <param name="code">The code, from the loopback listener or <see cref="ParseCode"/>.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The token.</returns>
    /// <exception cref="MastodonBadRequestException">
    /// The code is wrong, used or expired (<c>invalid_grant</c>), or the verifier does not match.
    /// </exception>
    /// <exception cref="MastodonUnauthorizedException">The client credentials are wrong (<c>invalid_client</c>).</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<OAuthToken> ExchangeCodeAsync(
        AppRegistration app, AuthorizationRequest request, string code, CancellationToken cancellationToken = default) {
        ArgumentNullException.ThrowIfNull(app);
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(code);

        var form = new QueryBuilder()
            .Add("GrantType", "authorization_code")
            .Add(nameof(code), code)
            .Add(nameof(app.ClientId), app.ClientId)
            .Add(nameof(app.ClientSecret), app.ClientSecret)
            .Add(nameof(request.RedirectUri), request.RedirectUri.OriginalString)
            .Add(nameof(request.CodeVerifier), request.CodeVerifier);

        return PostTokenAsync(request.TokenEndpoint, form, cancellationToken);
    }

    /// <summary>
    /// Gets a token that acts as the app, not a user (<c>POST /oauth/token</c>,
    /// <c>client_credentials</c>): what the older registration of an account needs, and what
    /// some servers ask for on public endpoints.
    /// </summary>
    /// <param name="baseUri">The server's API address.</param>
    /// <param name="app">The app, registered on this server.</param>
    /// <param name="scopes">The scopes to ask for: the app's, or fewer.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The app's token.</returns>
    /// <exception cref="MastodonException">The request failed.</exception>
    public Task<OAuthToken> GetAppTokenAsync(
        Uri baseUri, AppRegistration app, OAuthScopes scopes, CancellationToken cancellationToken = default) {
        ArgumentNullException.ThrowIfNull(baseUri);
        ArgumentNullException.ThrowIfNull(app);
        ArgumentNullException.ThrowIfNull(scopes);

        var form = new QueryBuilder()
            .Add("GrantType", "client_credentials")
            .Add(nameof(app.ClientId), app.ClientId)
            .Add(nameof(app.ClientSecret), app.ClientSecret)
            .Add("Scope", scopes.IsEmpty ? null : scopes.ToString());

        return PostTokenAsync(new Uri(MastodonClient.NormalizeBaseUri(baseUri), TokenPath), form, cancellationToken);
    }

    /// <summary>
    /// Revokes a token, a user's or the app's (<c>POST /oauth/revoke</c>), so it no longer works:
    /// signing out. Revoking a token twice is not an error.
    /// </summary>
    /// <param name="baseUri">The server's API address.</param>
    /// <param name="app">The app the token was issued to.</param>
    /// <param name="token">The access token.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A task that completes when the server has revoked the token.</returns>
    /// <exception cref="MastodonForbiddenException">The token was not issued to this app.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task RevokeTokenAsync(
        Uri baseUri, AppRegistration app, string token, CancellationToken cancellationToken = default) {
        ArgumentNullException.ThrowIfNull(app);
        ArgumentException.ThrowIfNullOrEmpty(token);

        var form = new QueryBuilder()
            .Add(nameof(app.ClientId), app.ClientId)
            .Add(nameof(app.ClientSecret), app.ClientSecret)
            .Add(nameof(token), token);

        return CreateHttp(baseUri).SendAsync(HttpMethod.Post, RevokePath, query: null, form.ToFormContent(), cancellationToken);
    }

    /// <summary>
    /// Checks that a token works and gets the app it belongs to
    /// (<c>GET /api/v1/apps/verify_credentials</c>). Either an app token or a user's token works.
    /// </summary>
    /// <param name="baseUri">The server's API address.</param>
    /// <param name="accessToken">The token.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The app.</returns>
    /// <exception cref="MastodonUnauthorizedException">The token is not valid.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<ApplicationInfo> VerifyAppAsync(
        Uri baseUri, string accessToken, CancellationToken cancellationToken = default) {
        ArgumentException.ThrowIfNullOrEmpty(accessToken);

        return CreateHttp(baseUri, accessToken)
            .GetAsync(VerifyAppPath, query: null, MastodonJsonContext.Default.ApplicationInfo, cancellationToken);
    }

    /// <summary>
    /// Gets the OpenID Connect claims about the user a token belongs to (<c>GET /oauth/userinfo</c>):
    /// who signed in, for an app that only needs to know that. The token needs the
    /// <see cref="OAuthScopes.Profile"/> scope. Mastodon 4.4 (<see cref="Servers.ServerFeature.OAuthUserInfo"/>).
    /// </summary>
    /// <param name="baseUri">The server's API address.</param>
    /// <param name="accessToken">The user's token.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The claims.</returns>
    /// <exception cref="MastodonUnauthorizedException">The token is not valid.</exception>
    /// <exception cref="MastodonForbiddenException">The token lacks the <c>profile</c> scope.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<OAuthUserInfo> GetUserInfoAsync(
        Uri baseUri, string accessToken, CancellationToken cancellationToken = default) {
        ArgumentException.ThrowIfNullOrEmpty(accessToken);

        return CreateHttp(baseUri, accessToken)
            .GetAsync(UserInfoPath, query: null, MastodonJsonContext.Default.OAuthUserInfo, cancellationToken);
    }

    private Task<OAuthToken> PostTokenAsync(Uri tokenEndpoint, QueryBuilder form, CancellationToken cancellationToken) =>
        CreateHttp(tokenEndpoint)
            .SendAsync(
                HttpMethod.Post, tokenEndpoint.PathAndQuery, query: null, form.ToFormContent(),
                MastodonJsonContext.Default.OAuthToken, cancellationToken, bodyHoldsSecrets: true);

    private MastodonHttp CreateHttp(Uri baseUri, string? accessToken = null) {
        ArgumentNullException.ThrowIfNull(baseUri);

        return new MastodonHttp(MastodonClient.NormalizeBaseUri(baseUri), accessToken, options);
    }

    // An endpoint the metadata names, when it is an absolute http or https address; else the path
    // on the server. An http endpoint of an https server (a proxy that writes http:// into its
    // links) is taken as https on the same host, so that the client secret, the code and the PKCE
    // verifier never go over plain HTTP.
    private static Uri Endpoint(string? fromMetadata, Uri serverUri, string defaultPath) {
        if (!Uri.TryCreate(fromMetadata, UriKind.Absolute, out var endpoint)
            || (endpoint.Scheme != Uri.UriSchemeHttps && endpoint.Scheme != Uri.UriSchemeHttp)) {
            return new Uri(serverUri, defaultPath);
        }

        return endpoint.Scheme == Uri.UriSchemeHttp && serverUri.Scheme == Uri.UriSchemeHttps
            ? new UriBuilder(endpoint) {
                Scheme = Uri.UriSchemeHttps,
                Port = endpoint.IsDefaultPort ? -1 : endpoint.Port,
            }.Uri
            : endpoint;
    }
}
