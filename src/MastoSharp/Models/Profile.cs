namespace Oire.MastoSharp.Models;

/// <summary>
/// The signed-in user's profile as they wrote it, with its settings: what a profile editor shows
/// (<see cref="Api.ProfileApi.GetAsync"/>). Mastodon 4.6
/// (<see cref="Servers.ServerFeature.ProfileApi"/>).
/// </summary>
public sealed record Profile {
    /// <summary>Gets the account's ID: a string, not always a number.</summary>
    public string Id { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the display name, which may be empty and may contain custom emoji shortcodes.</summary>
    public string DisplayName { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the bio as the user wrote it: plain text, not HTML.</summary>
    public string Note { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>
    /// Gets the profile's fields as the user wrote them, their values plain text. Empty when there
    /// are none.
    /// </summary>
    public IReadOnlyList<AccountField> Fields { get; init => field = value ?? []; } = [];

    /// <summary>
    /// Gets the bio as others see it, as HTML: untrusted, for the caller to sanitize. Empty when the
    /// server sent none.
    /// </summary>
    public string FormattedNote { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>
    /// Gets the profile's fields as others see them, their values HTML: untrusted, for the caller
    /// to sanitize. Empty when there are none, or when the server sent none.
    /// </summary>
    public IReadOnlyList<AccountField> FormattedFields { get; init => field = value ?? []; } = [];

    /// <summary>Gets the address of the avatar, or <see langword="null"/> when the user has none.</summary>
    public string? Avatar { get; init; }

    /// <summary>
    /// Gets the address of a still copy of the avatar, or <see langword="null"/> when the user has
    /// none.
    /// </summary>
    public string? AvatarStatic { get; init; }

    /// <summary>Gets the avatar's description (its alt text); empty when there is none.</summary>
    public string AvatarDescription { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>
    /// Gets the address of the header image, or <see langword="null"/> when the user has none.
    /// </summary>
    public string? Header { get; init; }

    /// <summary>
    /// Gets the address of a still copy of the header image, or <see langword="null"/> when the
    /// user has none.
    /// </summary>
    public string? HeaderStatic { get; init; }

    /// <summary>Gets the header image's description (its alt text); empty when there is none.</summary>
    public string HeaderDescription { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets whether the user approves each follow request by hand.</summary>
    public bool Locked { get; init; }

    /// <summary>Gets whether the account is marked as automated.</summary>
    public bool Bot { get; init; }

    /// <summary>
    /// Gets whether the user hides who they follow and who follows them, or
    /// <see langword="null"/> when the server did not say.
    /// </summary>
    public bool? HideCollections { get; init; }

    /// <summary>
    /// Gets whether the user opted into discovery, such as the profile directory, or
    /// <see langword="null"/> when they have not chosen.
    /// </summary>
    public bool? Discoverable { get; init; }

    /// <summary>Gets whether anyone may find the user's public posts by searching.</summary>
    public bool Indexable { get; init; }

    /// <summary>Gets whether the profile shows a Media tab.</summary>
    public bool ShowMedia { get; init; }

    /// <summary>Gets whether the Media tab includes media from the user's replies.</summary>
    public bool ShowMediaReplies { get; init; }

    /// <summary>Gets whether the profile shows a Featured tab.</summary>
    public bool ShowFeatured { get; init; }

    /// <summary>Gets the websites allowed to credit the user as an author. Empty when there are none.</summary>
    public IReadOnlyList<string> AttributionDomains { get; init => field = value ?? []; } = [];

    /// <summary>Gets the hashtags the user features on the profile. Empty when there are none.</summary>
    public IReadOnlyList<FeaturedTag> FeaturedTags { get; init => field = value ?? []; } = [];
}
