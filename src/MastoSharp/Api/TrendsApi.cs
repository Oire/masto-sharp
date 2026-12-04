using Oire.MastoSharp.Http;
using Oire.MastoSharp.Json;
using Oire.MastoSharp.Models;
using Oire.MastoSharp.Servers;

namespace Oire.MastoSharp.Api;

/// <summary>
/// What is trending on the server: hashtags, statuses and links, as its moderators allow them.
/// Reached through <see cref="MastodonClient.Trends"/>. Each list pages by its offset, not by the
/// <c>Link</c> header, and needs no token.
/// </summary>
public sealed class TrendsApi {
    private const string TrendsPath = "/api/v1/trends";

    private readonly MastodonClient client;

    internal TrendsApi(MastodonClient client) => this.client = client;

    /// <summary>
    /// Gets the hashtags trending on the server, most used first (<c>GET /api/v1/trends/tags</c>).
    /// Mastodon 3.5, which moved the list there from the older <c>GET /api/v1/trends</c>.
    /// </summary>
    /// <param name="limit">
    /// How many hashtags to return, or <see langword="null"/> (the default) for the server's
    /// default: 10 on Mastodon, at most 20.
    /// </param>
    /// <param name="offset">
    /// How many hashtags to skip, for the next page, or <see langword="null"/> (the default) for
    /// none.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The hashtags, each with its <see cref="Tag.History"/>; empty when nothing trends.</returns>
    /// <exception cref="MastodonException">The request failed.</exception>
    public Task<IReadOnlyList<Tag>> GetTagsAsync(
        int? limit = null, int? offset = null, CancellationToken cancellationToken = default) =>
        client.Http.GetAsync(
            TrendsPath + "/tags", Query(limit, offset), MastodonJsonContext.Default.IReadOnlyListTag,
            cancellationToken);

    /// <summary>
    /// Gets the statuses trending on the server, the most interacted with first
    /// (<c>GET /api/v1/trends/statuses</c>). Mastodon 3.5
    /// (<see cref="ServerFeature.TrendingStatusesAndLinks"/>).
    /// </summary>
    /// <param name="limit">
    /// How many statuses to return, or <see langword="null"/> (the default) for the server's
    /// default: 20 on Mastodon, at most 40.
    /// </param>
    /// <param name="offset">
    /// How many statuses to skip, for the next page, or <see langword="null"/> (the default) for
    /// none.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The statuses; empty when nothing trends.</returns>
    /// <exception cref="MastodonException">The request failed.</exception>
    public Task<IReadOnlyList<Status>> GetStatusesAsync(
        int? limit = null, int? offset = null, CancellationToken cancellationToken = default) =>
        client.Http.GetAsync(
            TrendsPath + "/statuses", Query(limit, offset), MastodonJsonContext.Default.IReadOnlyListStatus,
            cancellationToken);

    /// <summary>
    /// Gets the links trending on the server, the most shared first
    /// (<c>GET /api/v1/trends/links</c>). Mastodon 3.5
    /// (<see cref="ServerFeature.TrendingStatusesAndLinks"/>). The statuses that share one are
    /// <see cref="TimelinesApi.GetLinkAsync"/> (Mastodon 4.3).
    /// </summary>
    /// <param name="limit">
    /// How many links to return, or <see langword="null"/> (the default) for the server's
    /// default: 10 on Mastodon, at most 20.
    /// </param>
    /// <param name="offset">
    /// How many links to skip, for the next page, or <see langword="null"/> (the default) for
    /// none.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The links, each with its preview and <see cref="TrendsLink.History"/>; empty when nothing trends.</returns>
    /// <exception cref="MastodonException">The request failed.</exception>
    public Task<IReadOnlyList<TrendsLink>> GetLinksAsync(
        int? limit = null, int? offset = null, CancellationToken cancellationToken = default) =>
        client.Http.GetAsync(
            TrendsPath + "/links", Query(limit, offset), MastodonJsonContext.Default.IReadOnlyListTrendsLink,
            cancellationToken);

    private static QueryBuilder Query(int? limit, int? offset) =>
        new QueryBuilder().Add("Limit", limit).Add("Offset", offset);
}
