namespace Oire.MastoSharp.Auth;

/// <summary>
/// An app as a server describes it to the app itself (Mastodon's <c>Application</c>), from
/// <see cref="MastodonAuthorization.VerifyAppAsync"/>: what the app's token belongs to, without
/// the client credentials.
/// </summary>
public sealed record ApplicationInfo {
    /// <summary>Gets the app's ID on the server, or an empty string when the server sent none.</summary>
    public string Id { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the app's name.</summary>
    public string Name { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the address of the app's website, or <see langword="null"/> when it has none.</summary>
    public string? Website { get; init; }

    /// <summary>
    /// Gets the scopes the app may ask for. Empty when the server does not send them (before
    /// Mastodon 4.3).
    /// </summary>
    public IReadOnlyList<string> Scopes { get; init => field = value ?? []; } = [];

    /// <summary>
    /// Gets the app's redirect URIs. Empty when the server does not send them as a list (before
    /// Mastodon 4.3).
    /// </summary>
    public IReadOnlyList<string> RedirectUris { get; init => field = value ?? []; } = [];
}
