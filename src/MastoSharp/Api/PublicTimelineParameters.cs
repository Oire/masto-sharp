using Oire.MastoSharp.Http;

namespace Oire.MastoSharp.Api;

/// <summary>
/// Which posts of the public timeline to read, for <see cref="TimelinesApi.GetPublicAsync"/>. Each
/// filter is sent only when <see langword="true"/>; with none set, the timeline holds every public
/// post the server knows, local and remote.
/// </summary>
public sealed record PublicTimelineParameters {
    /// <summary>Gets whether to read only this server's own posts (<c>local</c>).</summary>
    public bool Local { get; init; }

    /// <summary>Gets whether to read only other servers' posts (<c>remote</c>). Mastodon 3.1.4.</summary>
    public bool Remote { get; init; }

    /// <summary>Gets whether to read only posts with media attached (<c>only_media</c>).</summary>
    public bool OnlyMedia { get; init; }

    internal void AddTo(QueryBuilder query) {
        query.Add(nameof(Local), Local ? true : null);
        query.Add(nameof(Remote), Remote ? true : null);
        query.Add(nameof(OnlyMedia), OnlyMedia ? true : null);
    }
}
