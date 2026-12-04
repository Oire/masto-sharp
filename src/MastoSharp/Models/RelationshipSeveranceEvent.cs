namespace Oire.MastoSharp.Models;

/// <summary>
/// What severed some of the user's follow relationships, on a
/// <see cref="NotificationType.SeveredRelationships"/> notification: a server or an account
/// suspended by a moderator, or a server the user blocked. Mastodon 4.3.
/// </summary>
public sealed record RelationshipSeveranceEvent {
    /// <summary>Gets the event's ID.</summary>
    public string Id { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets what severed the relationships.</summary>
    public RelationshipSeveranceEventType Type { get; init; }

    /// <summary>
    /// Gets whether the list of severed relationships is no longer available, because the
    /// server has purged what caused it.
    /// </summary>
    public bool Purged { get; init; }

    /// <summary>
    /// Gets the server's domain or the account's handle that the moderation or the block was
    /// about.
    /// </summary>
    public string TargetName { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets how many of the user's followers were removed.</summary>
    public int FollowersCount { get; init; }

    /// <summary>Gets how many accounts the user no longer follows.</summary>
    public int FollowingCount { get; init; }

    /// <summary>Gets when the event took place.</summary>
    public DateTimeOffset CreatedAt { get; init; }
}
