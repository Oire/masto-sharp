using System.Text.Json.Serialization;

namespace Oire.MastoSharp.Auth;

/// <summary>
/// A server's OAuth authorization server metadata (RFC 8414), from
/// <see cref="MastodonAuthorization.GetServerMetadataAsync"/>: its OAuth endpoints, the scopes it
/// knows, and whether it takes PKCE. Mastodon 4.3
/// (<see cref="Servers.ServerFeature.AuthorizationServerMetadata"/>).
/// </summary>
public sealed record AuthorizationServerMetadata {
    /// <summary>Gets the server's identifier as an issuer of tokens, an address.</summary>
    public string Issuer { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the address of the server's API documentation, or <see langword="null"/>.</summary>
    public string? ServiceDocumentation { get; init; }

    /// <summary>Gets the address of the authorization page, or <see langword="null"/> when the server sent none.</summary>
    public string? AuthorizationEndpoint { get; init; }

    /// <summary>Gets the address of the token endpoint, or <see langword="null"/> when the server sent none.</summary>
    public string? TokenEndpoint { get; init; }

    /// <summary>
    /// Gets the address where apps register (Mastodon's own <c>app_registration_endpoint</c>), or
    /// <see langword="null"/>.
    /// </summary>
    public string? AppRegistrationEndpoint { get; init; }

    /// <summary>Gets the address where tokens are revoked, or <see langword="null"/>.</summary>
    public string? RevocationEndpoint { get; init; }

    /// <summary>
    /// Gets the address of the OpenID Connect user information endpoint, or
    /// <see langword="null"/> when the server has none (before Mastodon 4.4).
    /// </summary>
    [JsonPropertyName("userinfo_endpoint")]
    public string? UserInfoEndpoint { get; init; }

    /// <summary>Gets the scopes the server knows. Empty when it did not say.</summary>
    public IReadOnlyList<string> ScopesSupported { get; init => field = value ?? []; } = [];

    /// <summary>Gets the OAuth response types the server takes, such as <c>code</c>.</summary>
    public IReadOnlyList<string> ResponseTypesSupported { get; init => field = value ?? []; } = [];

    /// <summary>Gets the ways the server can return the code, such as <c>query</c>.</summary>
    public IReadOnlyList<string> ResponseModesSupported { get; init => field = value ?? []; } = [];

    /// <summary>
    /// Gets the PKCE challenge methods the server takes, such as <c>S256</c>. Empty when it takes
    /// none, in which case an authorization request sends no challenge.
    /// </summary>
    public IReadOnlyList<string> CodeChallengeMethodsSupported { get; init => field = value ?? []; } = [];

    /// <summary>
    /// Gets the grants the token endpoint takes, such as <c>authorization_code</c> and
    /// <c>client_credentials</c>.
    /// </summary>
    public IReadOnlyList<string> GrantTypesSupported { get; init => field = value ?? []; } = [];

    /// <summary>Gets how the token endpoint takes the client's credentials, such as <c>client_secret_post</c>.</summary>
    public IReadOnlyList<string> TokenEndpointAuthMethodsSupported { get; init => field = value ?? []; } = [];

    /// <summary>
    /// Gets the <see cref="AuthorizationParameters.Prompt"/> values the server takes. Empty when it
    /// takes none (before Mastodon 5.0, <see cref="Servers.ServerFeature.OAuthSignUp"/>), and a
    /// sign-up through OAuth is not possible.
    /// </summary>
    public IReadOnlyList<OAuthPrompt> PromptValuesSupported { get; init => field = value ?? []; } = [];
}
