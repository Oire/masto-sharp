using Oire.MastoSharp.Http;

namespace Oire.MastoSharp.Api;

/// <summary>
/// Which of an account's posts to read, for <see cref="AccountsApi.GetStatusesAsync"/>. Each flag
/// is sent only when <see langword="true"/>; with none set, every post the user may see is read,
/// replies and reblogs included.
/// </summary>
public sealed record AccountStatusesParameters {
    /// <summary>Gets whether to read only posts with media attached (<c>only_media</c>).</summary>
    public bool OnlyMedia { get; init; }

    /// <summary>
    /// Gets whether to leave out replies to other accounts (<c>exclude_replies</c>); the account's
    /// replies to itself (threads) stay.
    /// </summary>
    public bool ExcludeReplies { get; init; }

    /// <summary>Gets whether to leave out reblogs (boosts) (<c>exclude_reblogs</c>).</summary>
    public bool ExcludeReblogs { get; init; }

    /// <summary>
    /// Gets whether to read only the account's pinned posts (<c>pinned</c>), which come in the
    /// server's order, not by pin.
    /// </summary>
    public bool Pinned { get; init; }

    /// <summary>
    /// Gets a hashtag, without the <c>#</c>, that every post must carry (<c>tagged</c>), or
    /// <see langword="null"/> (the default) for any.
    /// </summary>
    public string? Tagged { get; init; }

    /// <summary>
    /// Gets whether to leave out private mentions (direct messages) (<c>exclude_direct</c>).
    /// Mastodon 4.6 (<see cref="Servers.ServerFeature.ExcludeDirect"/>); other servers ignore it.
    /// </summary>
    public bool ExcludeDirect { get; init; }

    internal void AddTo(QueryBuilder query) {
        query.Add(nameof(OnlyMedia), OnlyMedia ? true : null);
        query.Add(nameof(ExcludeReplies), ExcludeReplies ? true : null);
        query.Add(nameof(ExcludeReblogs), ExcludeReblogs ? true : null);
        query.Add(nameof(Pinned), Pinned ? true : null);
        query.Add(nameof(Tagged), string.IsNullOrEmpty(Tagged) ? null : Tagged);
        query.Add(nameof(ExcludeDirect), ExcludeDirect ? true : null);
    }
}
