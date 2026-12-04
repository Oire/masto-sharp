namespace Oire.MastoSharp.Models;

/// <summary>
/// The relationship between the signed-in user and another account: who follows whom, blocks,
/// mutes, follow requests, whether the user features the account, and the user's private note on
/// it. Each action on an account (following, blocking, muting and the rest) returns it.
/// </summary>
public sealed record Relationship {
    /// <summary>Gets the other account's ID.</summary>
    public string Id { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets whether the user follows the account.</summary>
    public bool Following { get; init; }

    /// <summary>
    /// Gets whether the account's reblogs (boosts) show in the user's home timeline, when the user
    /// follows it.
    /// </summary>
    public bool ShowingReblogs { get; init; }

    /// <summary>
    /// Gets whether the user is notified when the account posts. Mastodon 3.3
    /// (<see cref="Servers.ServerFeature.FollowNotify"/>).
    /// </summary>
    public bool Notifying { get; init; }

    /// <summary>
    /// Gets the languages, as ISO 639-1 codes, of the account's posts that reach the user's home
    /// timeline. Empty when the user receives every language, which the server sends as
    /// <see langword="null"/>. Mastodon 4.0 (<see cref="Servers.ServerFeature.FollowLanguages"/>).
    /// </summary>
    public IReadOnlyList<string> Languages { get; init => field = value ?? []; } = [];

    /// <summary>Gets whether the account follows the user.</summary>
    public bool FollowedBy { get; init; }

    /// <summary>Gets whether the user blocks the account.</summary>
    public bool Blocking { get; init; }

    /// <summary>Gets whether the account blocks the user.</summary>
    public bool BlockedBy { get; init; }

    /// <summary>Gets whether the user mutes the account.</summary>
    public bool Muting { get; init; }

    /// <summary>Gets whether the user's mute of the account also hides its notifications.</summary>
    public bool MutingNotifications { get; init; }

    /// <summary>
    /// Gets when the user's mute of the account ends, or <see langword="null"/> when it does not
    /// end, the account is not muted, or the server did not say (before Mastodon 4.6).
    /// </summary>
    public DateTimeOffset? MutingExpiresAt { get; init; }

    /// <summary>
    /// Gets whether the user has asked to follow the account, which has not answered yet.
    /// </summary>
    public bool Requested { get; init; }

    /// <summary>
    /// Gets whether the account has asked to follow the user, who has not answered yet. Mastodon 4.1.
    /// </summary>
    public bool RequestedBy { get; init; }

    /// <summary>Gets whether the user blocks the account's whole server.</summary>
    public bool DomainBlocking { get; init; }

    /// <summary>Gets whether the user features (endorses) the account on their profile.</summary>
    public bool Endorsed { get; init; }

    /// <summary>
    /// Gets the user's private note on the account, empty when there is none. Mastodon 3.2
    /// (<see cref="Servers.ServerFeature.AccountNotes"/>).
    /// </summary>
    public string Note { get; init => field = value ?? string.Empty; } = string.Empty;
}
