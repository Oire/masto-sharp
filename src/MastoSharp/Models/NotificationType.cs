using System.Text.Json.Serialization;
using Oire.MastoSharp.Http;
using Oire.MastoSharp.Json;

namespace Oire.MastoSharp.Models;

/// <summary>
/// What a notification is about. An open set: a type the library does not know (a newer
/// Mastodon's, or another server's) is kept as the server sent it, and round-trips.
/// </summary>
/// <param name="Value">
/// The wire value, such as <c>mention</c>, or <see langword="null"/> when the server sent none.
/// </param>
[JsonConverter(typeof(OpenEnumConverter<NotificationType>))]
public readonly record struct NotificationType(string? Value): IOpenEnum<NotificationType> {
    /// <summary>Someone mentioned the user in a post (<c>mention</c>).</summary>
    public static NotificationType Mention { get; } = new("mention");

    /// <summary>
    /// Someone the user asked to be notified about posted (<c>status</c>). Mastodon 3.3
    /// (<see cref="Servers.ServerFeature.FollowNotify"/>).
    /// </summary>
    public static NotificationType Status { get; } = new("status");

    /// <summary>Someone reblogged (boosted) one of the user's posts (<c>reblog</c>).</summary>
    public static NotificationType Reblog { get; } = new("reblog");

    /// <summary>Someone followed the user (<c>follow</c>).</summary>
    public static NotificationType Follow { get; } = new("follow");

    /// <summary>Someone asked to follow the user (<c>follow_request</c>). Mastodon 3.1.</summary>
    public static NotificationType FollowRequest { get; } = new("follow_request");

    /// <summary>
    /// Someone favorited one of the user's posts (liked it, in Mastodon 5.0's interface). On the
    /// wire the type spells the word the British way, as Mastodon's API does throughout.
    /// </summary>
    public static NotificationType Favorite { get; } = new(WireNames.FavoriteNotificationType);

    /// <summary>A poll the user voted in or created has ended (<c>poll</c>). Mastodon 2.8.</summary>
    public static NotificationType Poll { get; } = new("poll");

    /// <summary>A post the user reblogged was edited (<c>update</c>). Mastodon 3.5.</summary>
    public static NotificationType Update { get; } = new("update");

    /// <summary>Someone signed up on the server (<c>admin.sign_up</c>), for its moderators. Mastodon 3.5.</summary>
    public static NotificationType AdminSignUp { get; } = new("admin.sign_up");

    /// <summary>
    /// A report was filed (<c>admin.report</c>), for the server's moderators; the notification
    /// carries the <see cref="Notification.Report"/>. Mastodon 4.0.
    /// </summary>
    public static NotificationType AdminReport { get; } = new("admin.report");

    /// <summary>
    /// Some of the user's follow relationships were severed by a moderation or a block
    /// (<c>severed_relationships</c>); the notification carries the <see cref="Notification.Event"/>.
    /// Mastodon 4.3.
    /// </summary>
    public static NotificationType SeveredRelationships { get; } = new("severed_relationships");

    /// <summary>
    /// A moderator acted on the user's account or warned the user (<c>moderation_warning</c>); the
    /// notification carries the <see cref="Notification.ModerationWarning"/>. Mastodon 4.3.
    /// </summary>
    public static NotificationType ModerationWarning { get; } = new("moderation_warning");

    /// <summary>
    /// Someone quoted one of the user's posts (<c>quote</c>). Mastodon 4.5
    /// (<see cref="Servers.ServerFeature.QuotesWrite"/>).
    /// </summary>
    public static NotificationType Quote { get; } = new("quote");

    /// <summary>
    /// A post the user quoted was edited (<c>quoted_update</c>); the notification's status is the
    /// user's quote, not the edited post. Mastodon 4.5
    /// (<see cref="Servers.ServerFeature.QuotesWrite"/>).
    /// </summary>
    public static NotificationType QuotedUpdate { get; } = new("quoted_update");

    /// <summary>
    /// Someone added the user to a collection (<c>added_to_collection</c>). Mastodon 4.6
    /// (<see cref="Servers.ServerFeature.Collections"/>).
    /// </summary>
    public static NotificationType AddedToCollection { get; } = new("added_to_collection");

    /// <summary>
    /// A collection the user is in was updated (<c>collection_update</c>). Mastodon 4.6
    /// (<see cref="Servers.ServerFeature.Collections"/>).
    /// </summary>
    public static NotificationType CollectionUpdate { get; } = new("collection_update");

    /// <summary>
    /// Someone reacted to one of the user's posts with an emoji, on Akkoma and Pleroma
    /// (<c>pleroma:emoji_reaction</c>); the notification carries <see cref="Notification.Emoji"/>
    /// and, for a custom emoji, <see cref="Notification.EmojiUrl"/>
    /// (<see cref="Servers.ServerFeature.EmojiReactions"/>).
    /// </summary>
    public static NotificationType PleromaEmojiReaction { get; } = new("pleroma:emoji_reaction");

    /// <summary>
    /// Someone sent the user a message in one of Pleroma's chats (<c>pleroma:chat_mention</c>);
    /// the notification carries the <see cref="Notification.ChatMessage"/>. Pleroma sends it only
    /// when the notifications are asked for it by type
    /// (<see cref="Servers.ServerFeature.Chats"/>).
    /// </summary>
    public static NotificationType PleromaChatMention { get; } = new("pleroma:chat_mention");

    /// <summary>
    /// Someone reacted to one of the user's posts with an emoji, on Fedibird and other Mastodon
    /// forks (<c>emoji_reaction</c>); the notification carries <see cref="Notification.Emoji"/>
    /// and, for a custom emoji, <see cref="Notification.EmojiUrl"/>
    /// (<see cref="Servers.ServerFeature.EmojiReactions"/>).
    /// </summary>
    public static NotificationType EmojiReaction { get; } = new("emoji_reaction");

    /// <summary>Returns the wire value, or an empty string when there is none.</summary>
    /// <returns>The wire value.</returns>
    public override string ToString() => Value ?? string.Empty;

    static NotificationType IOpenEnum<NotificationType>.FromValue(string value) => new(value);
}
