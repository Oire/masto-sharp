namespace Oire.MastoSharp.Models;

/// <summary>
/// An emoji reaction to an <see cref="Announcement"/>: the emoji, and how many users reacted with
/// it. Mastodon 3.1 (<see cref="Servers.ServerFeature.Announcements"/>).
/// </summary>
public sealed record AnnouncementReaction {
    /// <summary>
    /// Gets the emoji: a Unicode emoji, or a custom emoji's shortcode (without colons).
    /// </summary>
    public string Name { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets how many users reacted with the emoji.</summary>
    public int Count { get; init; }

    /// <summary>
    /// Gets whether the user reacted with the emoji, or <see langword="null"/> when the server
    /// does not say, as when there is no signed-in user.
    /// </summary>
    public bool? Me { get; init; }

    /// <summary>
    /// Gets the address of the custom emoji's image, or <see langword="null"/> for a Unicode emoji.
    /// </summary>
    public string? Url { get; init; }

    /// <summary>
    /// Gets the address of a still version of the custom emoji's image, or <see langword="null"/>
    /// for a Unicode emoji.
    /// </summary>
    public string? StaticUrl { get; init; }
}
