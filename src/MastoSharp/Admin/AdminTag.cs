using Oire.MastoSharp.Models;

namespace Oire.MastoSharp.Admin;

/// <summary>
/// A hashtag as the server's moderators see it (<see cref="AdminTagsApi"/>, and the trending ones
/// of <see cref="AdminTrendsApi.GetTagsAsync"/>): everything a <see cref="Tag"/> has, and whether
/// it may trend, link and be listed.
/// </summary>
public sealed record AdminTag {
    /// <summary>Gets the hashtag's ID on the server.</summary>
    public string Id { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the hashtag as it is displayed, without the <c>#</c>.</summary>
    public string Name { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the address of the hashtag's page on the server.</summary>
    public string Url { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>
    /// Gets the hashtag's use for each recent day (usually the past week), newest first. Empty
    /// when the server sent none.
    /// </summary>
    public IReadOnlyList<TagHistory> History { get; init => field = value ?? []; } = [];

    /// <summary>
    /// Gets whether the user follows the hashtag, or <see langword="null"/> when the server did
    /// not say.
    /// </summary>
    public bool? Following { get; init; }

    /// <summary>
    /// Gets whether the user features the hashtag on their profile, or <see langword="null"/>
    /// when the server did not say. Mastodon 4.4.
    /// </summary>
    public bool? Featuring { get; init; }

    /// <summary>Gets whether a moderator allowed the hashtag to trend.</summary>
    public bool Trendable { get; init; }

    /// <summary>Gets whether the hashtag links in posts and can be searched for.</summary>
    public bool Usable { get; init; }

    /// <summary>Gets whether the hashtag waits for a moderator to allow or refuse its trending.</summary>
    public bool RequiresReview { get; init; }

    /// <summary>
    /// Gets whether the hashtag may be listed in the profile directory and suggestions, or
    /// <see langword="null"/> when the server did not say (before Mastodon 4.2).
    /// </summary>
    public bool? Listable { get; init; }
}
