using Oire.MastoSharp.Http;

namespace Oire.MastoSharp.Api;

/// <summary>
/// Which posts of a hashtag's timeline to read, for <see cref="TimelinesApi.GetHashtagAsync"/>.
/// The additional tags are written without the <c>#</c>; each flag is sent only when
/// <see langword="true"/>, and an empty list is not sent.
/// </summary>
public sealed record HashtagTimelineParameters {
    /// <summary>
    /// Gets more tags, any of which a post may carry instead of the timeline's own (<c>any[]</c>).
    /// Empty by default.
    /// </summary>
    public IReadOnlyList<string> Any { get; init => field = value ?? []; } = [];

    /// <summary>
    /// Gets more tags, all of which a post must carry besides the timeline's own (<c>all[]</c>).
    /// Empty by default.
    /// </summary>
    public IReadOnlyList<string> All { get; init => field = value ?? []; } = [];

    /// <summary>Gets tags a post must not carry (<c>none[]</c>). Empty by default.</summary>
    public IReadOnlyList<string> None { get; init => field = value ?? []; } = [];

    /// <summary>Gets whether to read only this server's own posts (<c>local</c>).</summary>
    public bool Local { get; init; }

    /// <summary>Gets whether to read only other servers' posts (<c>remote</c>). Mastodon 3.3.</summary>
    public bool Remote { get; init; }

    /// <summary>Gets whether to read only posts with media attached (<c>only_media</c>).</summary>
    public bool OnlyMedia { get; init; }

    internal void AddTo(QueryBuilder query) {
        query.AddArray(nameof(Any), Any);
        query.AddArray(nameof(All), All);
        query.AddArray(nameof(None), None);
        query.Add(nameof(Local), Local ? true : null);
        query.Add(nameof(Remote), Remote ? true : null);
        query.Add(nameof(OnlyMedia), OnlyMedia ? true : null);
    }
}
