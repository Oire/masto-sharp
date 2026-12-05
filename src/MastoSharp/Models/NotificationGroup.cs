using System.Text.Json.Serialization;
using Oire.MastoSharp.Json;

namespace Oire.MastoSharp.Models;

/// <summary>
/// A group of similar notifications (several people favoriting or reblogging one post, say), or a
/// single notification, as grouped notifications return them. The accounts and the post it refers
/// to are in the <see cref="GroupedNotificationsResults"/> it came in:
/// <see cref="GroupedNotificationsResults.FindAccount"/> and
/// <see cref="GroupedNotificationsResults.FindStatus"/> find them. Mastodon 4.3
/// (<see cref="Servers.ServerFeature.GroupedNotifications"/>).
/// </summary>
public sealed record NotificationGroup {
    /// <summary>
    /// Gets the group's key, opaque. A notification left ungrouped has <c>ungrouped-</c> and its
    /// ID.
    /// </summary>
    public string GroupKey { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets how many notifications the group holds in all.</summary>
    public int NotificationsCount { get; init; }

    /// <summary>Gets what the group's notifications are about.</summary>
    public NotificationType Type { get; init; }

    /// <summary>
    /// Gets the ID of the group's most recent notification. Mastodon sends it as a number, which
    /// reads as its digits.
    /// </summary>
    [JsonConverter(typeof(StringOrNumberConverter))]
    public string MostRecentNotificationId { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>
    /// Gets the ID of the group's oldest notification on this page, or <see langword="null"/>
    /// outside a page of groups.
    /// </summary>
    public string? PageMinId { get; init; }

    /// <summary>
    /// Gets the ID of the group's newest notification on this page, or <see langword="null"/>
    /// outside a page of groups.
    /// </summary>
    public string? PageMaxId { get; init; }

    /// <summary>
    /// Gets when the group's newest notification on this page was created, or
    /// <see langword="null"/> outside a page of groups.
    /// </summary>
    public DateTimeOffset? LatestPageNotificationAt { get; init; }

    /// <summary>
    /// Gets the IDs of some of the accounts whose actions most recently joined the group, most
    /// recent first. Empty when there are none.
    /// </summary>
    public IReadOnlyList<string> SampleAccountIds { get; init => field = value ?? []; } = [];

    /// <summary>
    /// Gets the ID of the post the group is about, or <see langword="null"/> for a type that has
    /// none (see <see cref="Notification.Status"/>).
    /// </summary>
    public string? StatusId { get; init; }

    /// <summary>
    /// Gets the report of an <see cref="NotificationType.AdminReport"/> group, otherwise
    /// <see langword="null"/>.
    /// </summary>
    public Report? Report { get; init; }

    /// <summary>
    /// Gets what severed the user's relationships, on a
    /// <see cref="NotificationType.SeveredRelationships"/> group, otherwise <see langword="null"/>
    /// (<c>event</c>).
    /// </summary>
    public RelationshipSeveranceEvent? Event { get; init; }

    /// <summary>
    /// Gets the moderator's warning or action, on a
    /// <see cref="NotificationType.ModerationWarning"/> group, otherwise <see langword="null"/>.
    /// </summary>
    public AccountWarning? ModerationWarning { get; init; }

    /// <summary>
    /// Gets the collection of an <see cref="NotificationType.AddedToCollection"/> or
    /// <see cref="NotificationType.CollectionUpdate"/> group, otherwise <see langword="null"/>.
    /// Mastodon 4.6 (<see cref="Servers.ServerFeature.Collections"/>).
    /// </summary>
    public Collection? Collection { get; init; }

    /// <summary>
    /// Gets text to show for a type the client does not support, or <see langword="null"/> (see
    /// <see cref="Notification.Fallback"/>). Mastodon 4.6
    /// (<see cref="Servers.ServerFeature.NotificationSupportedTypes"/>).
    /// </summary>
    public NotificationFallback? Fallback { get; init; }
}
