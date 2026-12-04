using System.Text.Json.Serialization;

namespace Oire.MastoSharp.Auth;

/// <summary>
/// The standard OpenID Connect claims about the signed-in user, from
/// <see cref="MastodonAuthorization.GetUserInfoAsync"/>. Mastodon 4.4
/// (<see cref="Servers.ServerFeature.OAuthUserInfo"/>).
/// </summary>
public sealed record OAuthUserInfo {
    /// <summary>
    /// Gets the server that issued the token (<c>iss</c>), as the server metadata's
    /// <see cref="AuthorizationServerMetadata.Issuer"/> names it.
    /// </summary>
    [JsonPropertyName("iss")]
    public string Issuer { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>
    /// Gets the user's ActivityPub identifier (<c>sub</c>): unique across servers, unlike an
    /// account's ID.
    /// </summary>
    [JsonPropertyName("sub")]
    public string Subject { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the display name, which may contain custom emoji shortcodes.</summary>
    public string Name { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the username, without the domain.</summary>
    public string PreferredUsername { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the address of the profile's web page.</summary>
    public string Profile { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the address of the avatar, or of the server's default one.</summary>
    public string Picture { get; init => field = value ?? string.Empty; } = string.Empty;
}
