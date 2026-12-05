using Oire.MastoSharp.Http;

namespace Oire.MastoSharp.Api;

/// <summary>
/// What to leave out of the home timeline, for <see cref="TimelinesApi.GetHomeAsync"/>. Every
/// filter is Mastodon 5.0's (<see cref="Servers.ServerFeature.HomeTimelineFilters"/>) and is sent
/// only when <see langword="true"/>, so an older server sees the request it always did and
/// returns the whole timeline.
/// </summary>
public sealed record HomeTimelineParameters {
    /// <summary>Gets whether to leave out private mentions (direct messages) (<c>exclude_direct</c>).</summary>
    public bool ExcludeDirect { get; init; }

    /// <summary>Gets whether to leave out reblogs (boosts) (<c>exclude_reblogs</c>).</summary>
    public bool ExcludeReblogs { get; init; }

    /// <summary>Gets whether to leave out posts that quote another post (<c>exclude_quotes</c>).</summary>
    public bool ExcludeQuotes { get; init; }

    /// <summary>Gets whether to leave out replies (<c>exclude_replies</c>).</summary>
    public bool ExcludeReplies { get; init; }

    internal void AddTo(QueryBuilder query) {
        query.Add(nameof(ExcludeDirect), ExcludeDirect ? true : null);
        query.Add(nameof(ExcludeReblogs), ExcludeReblogs ? true : null);
        query.Add(nameof(ExcludeQuotes), ExcludeQuotes ? true : null);
        query.Add(nameof(ExcludeReplies), ExcludeReplies ? true : null);
    }
}
