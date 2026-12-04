namespace Oire.MastoSharp.Models;

/// <summary>
/// The emoji of an <see cref="NotificationType.EmojiReaction"/> notification as Fedibird and the
/// Mastodon forks that follow it send it (<c>emoji_reaction</c>). <see cref="Notification.Emoji"/>
/// and <see cref="Notification.EmojiUrl"/> read from it when the server sends no
/// <c>emoji</c> of its own, so a caller need not look here.
/// </summary>
public sealed record NotificationEmojiReaction {
    /// <summary>
    /// Gets the emoji itself, or a custom emoji's shortcode, without colons.
    /// </summary>
    public string Name { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>
    /// Gets the address of a custom emoji's image, or <see langword="null"/> for a Unicode emoji.
    /// </summary>
    public string? Url { get; init; }

    /// <summary>
    /// Gets the address of a still version of a custom emoji's image, or <see langword="null"/>
    /// for a Unicode emoji.
    /// </summary>
    public string? StaticUrl { get; init; }

    /// <summary>
    /// Gets the server a remote custom emoji comes from, or <see langword="null"/> for a local or
    /// a Unicode emoji.
    /// </summary>
    public string? Domain { get; init; }
}
