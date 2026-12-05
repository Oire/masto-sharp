namespace Oire.MastoSharp.Models;

/// <summary>
/// Who may read a server's feeds (<see cref="InstanceConfiguration.TimelinesAccess"/>). Mastodon 4.5.
/// </summary>
public sealed record InstanceTimelinesAccess {
    /// <summary>Gets who may read the public feeds.</summary>
    public InstanceFeedAccess LiveFeeds { get; init => field = value ?? new(); } = new();

    /// <summary>Gets who may read the hashtag feeds.</summary>
    public InstanceFeedAccess HashtagFeeds { get; init => field = value ?? new(); } = new();

    /// <summary>Gets who may read the feeds of trending links.</summary>
    public InstanceFeedAccess TrendingLinkFeeds { get; init => field = value ?? new(); } = new();
}
