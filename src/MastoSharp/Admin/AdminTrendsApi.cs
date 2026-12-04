using System.Text.Json.Serialization.Metadata;
using Oire.MastoSharp.Http;
using Oire.MastoSharp.Json;

namespace Oire.MastoSharp.Admin;

/// <summary>
/// What is trending on the server as its moderators review it (<c>/api/v1/admin/trends</c>),
/// reached through <see cref="AdminApi.Trends"/>: the links, statuses and hashtags that trend or
/// wait for review, and allowing or refusing them. Mastodon 3.5
/// (<see cref="Servers.ServerFeature.AdminTrends"/>); allowing and refusing, and the link
/// publishers, Mastodon 4.2 (<see cref="Servers.ServerFeature.AdminTrendsReview"/>).
/// </summary>
/// <remarks>
/// Reading needs <see cref="Auth.OAuthScopes.AdminRead"/>, and allowing or refusing needs
/// <see cref="Auth.OAuthScopes.AdminWrite"/>, granted to a user whose role may manage taxonomies.
/// A user without the permission reads what everyone reads through
/// <see cref="MastodonClient.Trends"/>, with nothing waiting for review, and gets a
/// <see cref="MastodonForbiddenException"/> for the rest. The three lists page by their offset,
/// not by the <c>Link</c> header.
/// </remarks>
public sealed class AdminTrendsApi {
    private const string TrendsPath = "/api/v1/admin/trends";

    private readonly MastodonClient client;

    internal AdminTrendsApi(MastodonClient client) => this.client = client;

    /// <summary>
    /// Gets the links trending on the server or waiting for review, the most shared first
    /// (<c>GET /api/v1/admin/trends/links</c>). Needs <see cref="Auth.OAuthScopes.AdminRead"/>.
    /// </summary>
    /// <param name="limit">
    /// How many links to return, or <see langword="null"/> (the default) for the server's default:
    /// 10 on Mastodon, at most 20.
    /// </param>
    /// <param name="offset">
    /// How many links to skip, for the next page, or <see langword="null"/> (the default) for none.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The links; empty when nothing trends.</returns>
    /// <exception cref="MastodonException">The request failed.</exception>
    public Task<IReadOnlyList<AdminTrendsLink>> GetLinksAsync(
        int? limit = null, int? offset = null, CancellationToken cancellationToken = default) =>
        client.Http.GetAsync(
            TrendsPath + "/links", Query(limit, offset), MastodonJsonContext.Default.IReadOnlyListAdminTrendsLink,
            cancellationToken);

    /// <summary>
    /// Gets the statuses trending on the server or waiting for review, the most interacted with
    /// first (<c>GET /api/v1/admin/trends/statuses</c>). Needs <see cref="Auth.OAuthScopes.AdminRead"/>.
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
    public Task<IReadOnlyList<AdminTrendsStatus>> GetStatusesAsync(
        int? limit = null, int? offset = null, CancellationToken cancellationToken = default) =>
        client.Http.GetAsync(
            TrendsPath + "/statuses", Query(limit, offset),
            MastodonJsonContext.Default.IReadOnlyListAdminTrendsStatus, cancellationToken);

    /// <summary>
    /// Gets the hashtags trending on the server or waiting for review, the most used first
    /// (<c>GET /api/v1/admin/trends/tags</c>). Needs <see cref="Auth.OAuthScopes.AdminRead"/>.
    /// Mastodon 4.0 sent plain hashtags here, without what only moderators see.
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
    /// <returns>The hashtags; empty when nothing trends.</returns>
    /// <exception cref="MastodonException">The request failed.</exception>
    public Task<IReadOnlyList<AdminTag>> GetTagsAsync(
        int? limit = null, int? offset = null, CancellationToken cancellationToken = default) =>
        client.Http.GetAsync(
            TrendsPath + "/tags", Query(limit, offset), MastodonJsonContext.Default.IReadOnlyListAdminTag,
            cancellationToken);

    /// <summary>
    /// Allows a link to trend (<c>POST /api/v1/admin/trends/links/:id/approve</c>). Mastodon 4.2.
    /// Needs <see cref="Auth.OAuthScopes.AdminWrite"/>.
    /// </summary>
    /// <param name="id">The link's <see cref="AdminTrendsLink.Id"/>.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The link, allowed.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonForbiddenException">The user may not manage taxonomies.</exception>
    /// <exception cref="MastodonNotFoundException">There is no such link.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<AdminTrendsLink> ApproveLinkAsync(string id, CancellationToken cancellationToken = default) =>
        PostAsync("links", id, "approve", MastodonJsonContext.Default.AdminTrendsLink, cancellationToken);

    /// <summary>
    /// Stops a link from trending (<c>POST /api/v1/admin/trends/links/:id/reject</c>). Mastodon
    /// 4.2. Needs <see cref="Auth.OAuthScopes.AdminWrite"/>.
    /// </summary>
    /// <param name="id">The link's <see cref="AdminTrendsLink.Id"/>.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The link, refused.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonForbiddenException">The user may not manage taxonomies.</exception>
    /// <exception cref="MastodonNotFoundException">There is no such link.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<AdminTrendsLink> RejectLinkAsync(string id, CancellationToken cancellationToken = default) =>
        PostAsync("links", id, "reject", MastodonJsonContext.Default.AdminTrendsLink, cancellationToken);

    /// <summary>
    /// Allows a status to trend (<c>POST /api/v1/admin/trends/statuses/:id/approve</c>). Mastodon
    /// 4.2. Needs <see cref="Auth.OAuthScopes.AdminWrite"/>.
    /// </summary>
    /// <param name="id">The status's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The status, allowed.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonForbiddenException">The user may not manage taxonomies.</exception>
    /// <exception cref="MastodonNotFoundException">There is no such status.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<AdminTrendsStatus> ApproveStatusAsync(string id, CancellationToken cancellationToken = default) =>
        PostAsync("statuses", id, "approve", MastodonJsonContext.Default.AdminTrendsStatus, cancellationToken);

    /// <summary>
    /// Stops a status from trending (<c>POST /api/v1/admin/trends/statuses/:id/reject</c>).
    /// Mastodon 4.2. Needs <see cref="Auth.OAuthScopes.AdminWrite"/>.
    /// </summary>
    /// <param name="id">The status's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The status, refused.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonForbiddenException">The user may not manage taxonomies.</exception>
    /// <exception cref="MastodonNotFoundException">There is no such status.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<AdminTrendsStatus> RejectStatusAsync(string id, CancellationToken cancellationToken = default) =>
        PostAsync("statuses", id, "reject", MastodonJsonContext.Default.AdminTrendsStatus, cancellationToken);

    /// <summary>
    /// Allows a hashtag to trend (<c>POST /api/v1/admin/trends/tags/:id/approve</c>). Mastodon
    /// 4.2. Needs <see cref="Auth.OAuthScopes.AdminWrite"/>.
    /// </summary>
    /// <param name="id">The hashtag's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The hashtag, allowed.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonForbiddenException">The user may not manage taxonomies.</exception>
    /// <exception cref="MastodonNotFoundException">There is no such hashtag.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<AdminTag> ApproveTagAsync(string id, CancellationToken cancellationToken = default) =>
        PostAsync("tags", id, "approve", MastodonJsonContext.Default.AdminTag, cancellationToken);

    /// <summary>
    /// Stops a hashtag from trending (<c>POST /api/v1/admin/trends/tags/:id/reject</c>). Mastodon
    /// 4.2. Needs <see cref="Auth.OAuthScopes.AdminWrite"/>.
    /// </summary>
    /// <param name="id">The hashtag's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The hashtag, refused.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonForbiddenException">The user may not manage taxonomies.</exception>
    /// <exception cref="MastodonNotFoundException">There is no such hashtag.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<AdminTag> RejectTagAsync(string id, CancellationToken cancellationToken = default) =>
        PostAsync("tags", id, "reject", MastodonJsonContext.Default.AdminTag, cancellationToken);

    /// <summary>
    /// Gets a page of the sites whose links may trend (<c>GET /api/v1/admin/trends/links/publishers</c>),
    /// to allow or refuse each as a whole. Mastodon 4.2. Needs <see cref="Auth.OAuthScopes.AdminRead"/>.
    /// </summary>
    /// <param name="paging">
    /// Which page, or <see langword="null"/> (the default) for the first. Mastodon returns 100
    /// publishers by default, and at most 200.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The page of publishers.</returns>
    /// <exception cref="MastodonForbiddenException">The user may not manage taxonomies.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Page<AdminLinkPublisher>> GetLinkPublishersAsync(
        Paging? paging = null, CancellationToken cancellationToken = default) {
        var query = new QueryBuilder();
        paging?.AddTo(query);

        return client.Http.GetPageAsync(
            TrendsPath + "/links/publishers", query, MastodonJsonContext.Default.IReadOnlyListAdminLinkPublisher,
            cancellationToken);
    }

    /// <summary>
    /// Allows a site's links to trend (<c>POST /api/v1/admin/trends/links/publishers/:id/approve</c>).
    /// Mastodon 4.2. Needs <see cref="Auth.OAuthScopes.AdminWrite"/>.
    /// </summary>
    /// <param name="id">The publisher's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The publisher, allowed.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonForbiddenException">The user may not manage taxonomies.</exception>
    /// <exception cref="MastodonNotFoundException">There is no such publisher.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<AdminLinkPublisher> ApproveLinkPublisherAsync(
        string id, CancellationToken cancellationToken = default) =>
        PostAsync("links/publishers", id, "approve", MastodonJsonContext.Default.AdminLinkPublisher, cancellationToken);

    /// <summary>
    /// Stops a site's links from trending (<c>POST /api/v1/admin/trends/links/publishers/:id/reject</c>).
    /// Mastodon 4.2. Needs <see cref="Auth.OAuthScopes.AdminWrite"/>.
    /// </summary>
    /// <param name="id">The publisher's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The publisher, refused.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonForbiddenException">The user may not manage taxonomies.</exception>
    /// <exception cref="MastodonNotFoundException">There is no such publisher.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<AdminLinkPublisher> RejectLinkPublisherAsync(
        string id, CancellationToken cancellationToken = default) =>
        PostAsync("links/publishers", id, "reject", MastodonJsonContext.Default.AdminLinkPublisher, cancellationToken);

    // Every method's ID parameter is named id, so the exception names the caller's parameter.
    private Task<T> PostAsync<T>(
        string kind, string id, string action, JsonTypeInfo<T> responseType,
        CancellationToken cancellationToken) {
        ArgumentException.ThrowIfNullOrEmpty(id);

        return client.Http.SendAsync(
            HttpMethod.Post, $"{TrendsPath}/{kind}/{Uri.EscapeDataString(id)}/{action}", query: null, content: null,
            responseType, cancellationToken);
    }

    private static QueryBuilder Query(int? limit, int? offset) =>
        new QueryBuilder().Add("Limit", limit).Add("Offset", offset);
}
