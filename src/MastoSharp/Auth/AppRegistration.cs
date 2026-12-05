using System.Text;
using System.Text.Json.Serialization;
using Oire.MastoSharp.Json;

namespace Oire.MastoSharp.Auth;

/// <summary>
/// An app registered on a server (Mastodon's <c>CredentialApplication</c>), with the client
/// credentials that sign-in needs. Keep it, the client secret encrypted, to sign in again and to
/// revoke tokens; <see cref="MastodonJsonContext"/> serializes it.
/// </summary>
/// <remarks>
/// <see cref="ToString"/> leaves the client secret out.
/// </remarks>
public sealed record AppRegistration {
    /// <summary>Gets the app's ID on the server.</summary>
    public string Id { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the app's name.</summary>
    public string Name { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the address of the app's website, or <see langword="null"/> when it has none.</summary>
    public string? Website { get; init; }

    /// <summary>
    /// Gets the scopes the app may ask for. A server that does not send them (before Mastodon
    /// 4.3, and other servers) gets the ones the app was registered with.
    /// </summary>
    public IReadOnlyList<string> Scopes { get; init => field = value ?? []; } = [];

    /// <summary>
    /// Gets the redirect URIs the app was registered with. A server that does not send them as a
    /// list (before Mastodon 4.3, and other servers) gets the ones the app was registered with.
    /// </summary>
    public IReadOnlyList<string> RedirectUris { get; init => field = value ?? []; } = [];

    /// <summary>Gets the client ID, which sign-in sends to the server.</summary>
    public string ClientId { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>
    /// Gets the client secret, which exchanging a code, getting an app token and revoking a token
    /// send. Treat it as a password.
    /// </summary>
    public string ClientSecret { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>
    /// Gets when the client secret expires, or <see langword="null"/> when it never does (the
    /// wire's <c>0</c>, which Mastodon always sends) or the server did not say.
    /// </summary>
    [JsonConverter(typeof(UnixTimeNeverConverter))]
    public DateTimeOffset? ClientSecretExpiresAt { get; init; }

    private bool PrintMembers(StringBuilder builder) {
        builder.Append($"{nameof(Id)} = {Id}, {nameof(Name)} = {Name}, {nameof(Website)} = {Website}, ");
        builder.Append($"{nameof(Scopes)} = [{string.Join(", ", Scopes)}], ");
        builder.Append($"{nameof(RedirectUris)} = [{string.Join(", ", RedirectUris)}], ");
        builder.Append($"{nameof(ClientId)} = {ClientId}, {nameof(ClientSecretExpiresAt)} = {ClientSecretExpiresAt:O}");

        return true;
    }
}
