namespace Oire.MastoSharp.Models;

/// <summary>
/// A hashtag an account features on its profile, with how often it used the hashtag. Mastodon 3.0
/// (<see cref="Servers.ServerFeature.FeaturedTags"/>).
/// </summary>
public sealed record FeaturedTag {
    /// <summary>Gets the featured tag's ID: a string, not always a number.</summary>
    public string Id { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the hashtag, without the <c>#</c>.</summary>
    public string Name { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>
    /// Gets the address of the page of the account's posts with the hashtag; empty before
    /// Mastodon 3.3.
    /// </summary>
    public string Url { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>
    /// Gets how many of the account's posts carry the hashtag. Mastodon sends it as a string, which
    /// is read as a number.
    /// </summary>
    public int StatusesCount { get; init; }

    /// <summary>
    /// Gets the day of the account's latest post with the hashtag (a date alone reads as midnight
    /// UTC), or <see langword="null"/> when there is none.
    /// </summary>
    public DateTimeOffset? LastStatusAt { get; init; }
}
