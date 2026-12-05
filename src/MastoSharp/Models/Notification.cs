using Oire.MastoSharp.Extensions;

namespace Oire.MastoSharp.Models;

/// <summary>
/// A notification: something that happened to the user's account or posts, and who did it. Which
/// of the optional parts it carries depends on its <see cref="Type"/>.
/// </summary>
public sealed record Notification {
    /// <summary>
    /// Gets the notification's ID: a string, not always a number. Order IDs with
    /// <see cref="MastodonId.Compare"/>.
    /// </summary>
    public string Id { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets what the notification is about.</summary>
    public NotificationType Type { get; init; }

    /// <summary>
    /// Gets the key the notification shares with similar ones, which grouped notifications group
    /// by (<see cref="NotificationGroup.GroupKey"/>), or <see langword="null"/> when the server
    /// sends none. Opaque; a notification that is not grouped has <c>ungrouped-</c> and its ID.
    /// Mastodon 4.3 (<see cref="Servers.ServerFeature.GroupedNotifications"/>).
    /// </summary>
    public string? GroupKey { get; init; }

    /// <summary>Gets when the notification was created.</summary>
    public DateTimeOffset CreatedAt { get; init; }

    /// <summary>Gets the account whose action caused the notification.</summary>
    public Account Account { get; init => field = value ?? new(); } = new();

    /// <summary>
    /// Gets the post the notification is about, or <see langword="null"/> for a type that has
    /// none. It comes with a favorite, a reblog, a mention, a new post, a poll, an edit, a quote,
    /// an emoji reaction, and an edited quoted post (where it is the user's own quote, not the
    /// edited post).
    /// </summary>
    public Status? Status { get; init; }

    /// <summary>
    /// Gets the report of an <see cref="NotificationType.AdminReport"/> notification, otherwise
    /// <see langword="null"/>. Mastodon 4.0.
    /// </summary>
    public Report? Report { get; init; }

    /// <summary>
    /// Gets what severed the user's relationships, on a
    /// <see cref="NotificationType.SeveredRelationships"/> notification, otherwise
    /// <see langword="null"/> (<c>event</c>). Mastodon 4.3.
    /// </summary>
    public RelationshipSeveranceEvent? Event { get; init; }

    /// <summary>
    /// Gets the moderator's warning or action, on a
    /// <see cref="NotificationType.ModerationWarning"/> notification, otherwise
    /// <see langword="null"/>. Mastodon 4.3.
    /// </summary>
    public AccountWarning? ModerationWarning { get; init; }

    /// <summary>
    /// Gets the collection of an <see cref="NotificationType.AddedToCollection"/> or
    /// <see cref="NotificationType.CollectionUpdate"/> notification, otherwise
    /// <see langword="null"/>. Mastodon 4.6 (<see cref="Servers.ServerFeature.Collections"/>).
    /// </summary>
    public Collection? Collection { get; init; }

    /// <summary>
    /// Gets text to show for a type the client does not support, or <see langword="null"/>. The
    /// server sends it only when the request listed the supported types and this type was not
    /// among them. Mastodon 4.6 (<see cref="Servers.ServerFeature.NotificationSupportedTypes"/>).
    /// </summary>
    public NotificationFallback? Fallback { get; init; }

    /// <summary>
    /// Gets the emoji of an emoji reaction (<see cref="NotificationType.PleromaEmojiReaction"/>
    /// or <see cref="NotificationType.EmojiReaction"/>): the emoji itself, or a custom emoji's
    /// shortcode (Akkoma and Pleroma write it <c>:shortcode:</c>, Fedibird without the colons);
    /// <see langword="null"/> on every other notification. When the server sends no
    /// <c>emoji</c>, it is read from <see cref="EmojiReaction"/>
    /// (<see cref="Servers.ServerFeature.EmojiReactions"/>).
    /// </summary>
    public string? Emoji { get => field ?? EmojiReaction?.Name; init; }

    /// <summary>
    /// Gets the address of a custom emoji's image, on an emoji reaction; <see langword="null"/>
    /// for a Unicode emoji and on every other notification. When the server sends no
    /// <c>emoji_url</c>, it is read from <see cref="EmojiReaction"/>
    /// (<see cref="Servers.ServerFeature.EmojiReactions"/>).
    /// </summary>
    public string? EmojiUrl { get => field ?? EmojiReaction?.Url; init; }

    /// <summary>
    /// Gets the reaction as Fedibird and the forks that follow it send it, on their
    /// <see cref="NotificationType.EmojiReaction"/> notifications; <see langword="null"/>
    /// otherwise. <see cref="Emoji"/> and <see cref="EmojiUrl"/> already read from it
    /// (<see cref="Servers.ServerFeature.EmojiReactions"/>).
    /// </summary>
    public NotificationEmojiReaction? EmojiReaction { get; init; }

    /// <summary>
    /// Gets the chat message of a <see cref="NotificationType.PleromaChatMention"/> notification,
    /// otherwise <see langword="null"/>. Pleroma's chats, not Mastodon's
    /// (<see cref="Servers.ServerFeature.Chats"/>).
    /// </summary>
    public ChatMessage? ChatMessage { get; init; }
}
