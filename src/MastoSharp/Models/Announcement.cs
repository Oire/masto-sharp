namespace Oire.MastoSharp.Models;

/// <summary>
/// An announcement the server's administrators publish to its users, with the emoji reactions
/// users add to it. Mastodon 3.1 (<see cref="Servers.ServerFeature.Announcements"/>).
/// </summary>
public sealed record Announcement {
    /// <summary>Gets the announcement's ID.</summary>
    public string Id { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>
    /// Gets the announcement's text, as HTML: untrusted, for the caller to sanitize.
    /// </summary>
    public string Content { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>
    /// Gets when the event the announcement is about starts, or <see langword="null"/> when it
    /// gives no time. A date alone, when <see cref="AllDay"/> is set.
    /// </summary>
    public DateTimeOffset? StartsAt { get; init; }

    /// <summary>
    /// Gets when the event the announcement is about ends, or <see langword="null"/> when it gives
    /// no time. A date alone, when <see cref="AllDay"/> is set.
    /// </summary>
    public DateTimeOffset? EndsAt { get; init; }

    /// <summary>
    /// Gets whether <see cref="StartsAt"/> and <see cref="EndsAt"/> are dates alone, with no time
    /// of day; <see langword="false"/> when the announcement gives neither.
    /// </summary>
    public bool AllDay { get; init; }

    /// <summary>Gets when the announcement was published.</summary>
    public DateTimeOffset PublishedAt { get; init; }

    /// <summary>Gets when the announcement was last changed.</summary>
    public DateTimeOffset UpdatedAt { get; init; }

    /// <summary>
    /// Gets whether the user has read (dismissed) the announcement, or <see langword="null"/> when
    /// the server does not say: Mastodon sends it only to a signed-in user, and not in a streamed
    /// announcement (<see cref="Streaming.AnnouncementEvent"/>).
    /// </summary>
    public bool? Read { get; init; }

    /// <summary>Gets the accounts the text mentions. Empty when there are none.</summary>
    public IReadOnlyList<AnnouncementAccount> Mentions { get; init => field = value ?? []; } = [];

    /// <summary>Gets the statuses the text links to. Empty when there are none.</summary>
    public IReadOnlyList<AnnouncementStatus> Statuses { get; init => field = value ?? []; } = [];

    /// <summary>Gets the hashtags in the text. Empty when there are none.</summary>
    public IReadOnlyList<Tag> Tags { get; init => field = value ?? []; } = [];

    /// <summary>Gets the custom emoji the text uses. Empty when there are none.</summary>
    public IReadOnlyList<CustomEmoji> Emojis { get; init => field = value ?? []; } = [];

    /// <summary>Gets the emoji reactions to the announcement. Empty when there are none.</summary>
    public IReadOnlyList<AnnouncementReaction> Reactions { get; init => field = value ?? []; } = [];

    /// <summary>
    /// Gets whether users may react to the announcement, or <see langword="null"/> when the server
    /// does not say: before Mastodon 5.0, which always allows them. On Mastodon 5.0 a server can
    /// turn reactions off (<see cref="Servers.ServerFeature.AnnouncementReactionsSwitch"/>), and a
    /// reaction it refuses is a <see cref="MastodonBadRequestException"/>.
    /// </summary>
    public bool? ReactionsAllowed { get; init; }
}
