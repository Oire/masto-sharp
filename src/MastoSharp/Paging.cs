using Oire.MastoSharp.Http;

namespace Oire.MastoSharp;

/// <summary>
/// Which page of a list to fetch: the IDs it starts after or before, and how many items it holds.
/// A <see cref="Page{T}"/> gives the paging of the pages beside it, in
/// <see cref="Page{T}.Next"/> and <see cref="Page{T}.Previous"/>.
/// </summary>
/// <remarks>
/// The IDs are opaque: some lists (favorites, bookmarks, blocks, mutes, follow requests) page by
/// IDs of their own rather than the IDs of the items they hold, so take them from a page's
/// <see cref="Page{T}.Next"/> and <see cref="Page{T}.Previous"/> rather than from its items.
/// </remarks>
/// <param name="MaxId">
/// Items older than this ID (<c>max_id</c>), or <see langword="null"/> for no upper bound.
/// </param>
/// <param name="MinId">
/// The items immediately newer than this ID (<c>min_id</c>), for reading forward without a gap,
/// or <see langword="null"/>.
/// </param>
/// <param name="SinceId">
/// The newest items, as long as they are newer than this ID (<c>since_id</c>), or
/// <see langword="null"/>. Unlike <paramref name="MinId"/>, it may leave a gap.
/// </param>
/// <param name="Limit">
/// How many items to return, or <see langword="null"/> for the server's default (20 on Mastodon
/// for most lists, with a maximum of 40 or 80 depending on the list).
/// </param>
public sealed record Paging(string? MaxId = null, string? MinId = null, string? SinceId = null, int? Limit = null) {
    /// <summary>
    /// Gets the paging of the newest items.
    /// </summary>
    /// <param name="limit">How many items, or <see langword="null"/> for the server's default.</param>
    /// <returns>A paging with no ID set.</returns>
    public static Paging Latest(int? limit = null) => new(Limit: limit);

    /// <summary>
    /// Gets the paging of the items older than <paramref name="maxId"/>.
    /// </summary>
    /// <param name="maxId">The ID the items are older than.</param>
    /// <param name="limit">How many items, or <see langword="null"/> for the server's default.</param>
    /// <returns>A paging with <see cref="MaxId"/> set.</returns>
    public static Paging Older(string maxId, int? limit = null) {
        ArgumentException.ThrowIfNullOrEmpty(maxId);

        return new(MaxId: maxId, Limit: limit);
    }

    /// <summary>
    /// Gets the paging of the items immediately newer than <paramref name="minId"/>.
    /// </summary>
    /// <param name="minId">The ID the items are newer than.</param>
    /// <param name="limit">How many items, or <see langword="null"/> for the server's default.</param>
    /// <returns>A paging with <see cref="MinId"/> set.</returns>
    public static Paging Newer(string minId, int? limit = null) {
        ArgumentException.ThrowIfNullOrEmpty(minId);

        return new(MinId: minId, Limit: limit);
    }

    internal void AddTo(QueryBuilder query) {
        query.Add(nameof(MaxId), MaxId);
        query.Add(nameof(MinId), MinId);
        query.Add(nameof(SinceId), SinceId);
        query.Add(nameof(Limit), Limit);
    }
}
