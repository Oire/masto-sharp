namespace Oire.MastoSharp.Models;

/// <summary>
/// One of the user's lists of accounts (custom feeds, in Mastodon 5.0's interface), whose posts
/// make the list's timeline. Named so that it never clashes with
/// <see cref="System.Collections.Generic.List{T}"/>.
/// </summary>
public sealed record MastodonList {
    /// <summary>Gets the list's ID: a string, not always a number.</summary>
    public string Id { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the list's title, as the user named it.</summary>
    public string Title { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>
    /// Gets which replies the list's timeline shows. Its value is <see langword="null"/> when the
    /// server sent none (before Mastodon 3.3).
    /// </summary>
    public ListRepliesPolicy RepliesPolicy { get; init; }

    /// <summary>
    /// Gets whether the list's members are left out of the user's home timeline, so their posts
    /// show only in the list. Mastodon 4.2 (<see cref="Servers.ServerFeature.ExclusiveLists"/>);
    /// <see langword="false"/> on servers that do not say.
    /// </summary>
    public bool Exclusive { get; init; }
}
