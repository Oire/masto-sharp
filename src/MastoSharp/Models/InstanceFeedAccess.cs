namespace Oire.MastoSharp.Models;

/// <summary>
/// Who may read the local and the remote posts of one kind of feed (<see cref="InstanceTimelinesAccess"/>).
/// </summary>
public sealed record InstanceFeedAccess {
    /// <summary>Gets who may read the server's own posts in the feed.</summary>
    public FeedAccess Local { get; init; }

    /// <summary>Gets who may read other servers' posts in the feed.</summary>
    public FeedAccess Remote { get; init; }
}
