using System.Text;
using System.Text.Json.Serialization;
using Oire.MastoSharp.Json;

namespace Oire.MastoSharp.Auth;

/// <summary>
/// An access token (Mastodon's <c>Token</c>): a user's, from
/// <see cref="MastodonAuthorization.ExchangeCodeAsync"/>, or the app's own, from
/// <see cref="MastodonAuthorization.GetAppTokenAsync"/>. Give <see cref="AccessToken"/> to a
/// <see cref="MastodonClient"/>; <see cref="MastodonJsonContext"/> serializes it.
/// </summary>
/// <remarks>
/// <see cref="ToString"/> leaves the access token out.
/// </remarks>
public sealed record OAuthToken {
    /// <summary>Gets the access token. Treat it as a password.</summary>
    public string AccessToken { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the token's type, <c>Bearer</c> on every server.</summary>
    public string TokenType { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>
    /// Gets the scopes the token was granted, space-separated (<see cref="OAuthScopes.Parse"/>
    /// reads them), which may be fewer than were asked for.
    /// </summary>
    public string Scope { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>
    /// Gets when the token was created, or <see langword="null"/> when the server did not say.
    /// The wire carries Unix seconds.
    /// </summary>
    [JsonConverter(typeof(UnixTimeConverter))]
    public DateTimeOffset? CreatedAt { get; init; }

    private bool PrintMembers(StringBuilder builder) {
        builder.Append($"{nameof(TokenType)} = {TokenType}, {nameof(Scope)} = {Scope}, {nameof(CreatedAt)} = {CreatedAt:O}");

        return true;
    }
}
