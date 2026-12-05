using Oire.MastoSharp.Http;
using Oire.MastoSharp.Json;
using Oire.MastoSharp.Models;

namespace Oire.MastoSharp.Api;

/// <summary>
/// Timelines: the home timeline, the public and hashtag timelines, a list's and a trending link's,
/// and the user's favorites and bookmarks. Every method reads one page, newest first, and returns
/// the paging of the pages beside it. Reached through <see cref="MastodonClient.Timelines"/>.
/// </summary>
public sealed class TimelinesApi {
    private const string TimelinesPath = "/api/v1/timelines";

    private readonly MastodonClient client;

    internal TimelinesApi(MastodonClient client) => this.client = client;

    /// <summary>
    /// Gets a page of the home timeline (<c>GET /api/v1/timelines/home</c>): the posts of the
    /// accounts and hashtags the user follows, and the user's own.
    /// </summary>
    /// <param name="parameters">
    /// What to leave out (Mastodon 5.0, <see cref="Servers.ServerFeature.HomeTimelineFilters"/>),
    /// or <see langword="null"/> (the default) for nothing.
    /// </param>
    /// <param name="paging">Which page, or <see langword="null"/> (the default) for the newest.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The page of posts.</returns>
    /// <exception cref="MastodonUnauthorizedException">The client has no token, or the token is no longer valid.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Page<Status>> GetHomeAsync(
        HomeTimelineParameters? parameters = null, Paging? paging = null, CancellationToken cancellationToken = default) {
        var query = new QueryBuilder();
        parameters?.AddTo(query);

        return GetPageAsync(TimelinesPath + "/home", query, paging, cancellationToken);
    }

    /// <summary>
    /// Gets a page of the public timeline (<c>GET /api/v1/timelines/public</c>): the public posts
    /// the server knows, its own and, unless <see cref="PublicTimelineParameters.Local"/> is set,
    /// other servers'.
    /// </summary>
    /// <remarks>
    /// To read another server's public timeline, use an anonymous client on that server:
    /// <c>new MastodonClient(info.ApiBaseUri, null).Timelines.GetPublicAsync(new() { Local = true })</c>,
    /// with <c>info</c> from <see cref="Servers.ServerDetector.DetectAsync"/>. A server may refuse
    /// its timelines to anonymous readers (Mastodon 3.0 and later when public preview is off, and
    /// each of its live feeds separately since 4.5): that arrives as a
    /// <see cref="MastodonUnauthorizedException"/> or a <see cref="MastodonValidationException"/>.
    /// </remarks>
    /// <param name="parameters">Which posts, or <see langword="null"/> (the default) for all.</param>
    /// <param name="paging">Which page, or <see langword="null"/> (the default) for the newest.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The page of posts.</returns>
    /// <exception cref="MastodonUnauthorizedException">The server refuses the timeline to anonymous readers.</exception>
    /// <exception cref="MastodonValidationException">The server refuses the timeline to anonymous readers.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Page<Status>> GetPublicAsync(
        PublicTimelineParameters? parameters = null, Paging? paging = null,
        CancellationToken cancellationToken = default) {
        var query = new QueryBuilder();
        parameters?.AddTo(query);

        return GetPageAsync(TimelinesPath + "/public", query, paging, cancellationToken);
    }

    /// <summary>
    /// Gets a page of a hashtag's timeline (<c>GET /api/v1/timelines/tag/:hashtag</c>): the public
    /// posts that carry it. Like the public timeline, a server may refuse it to anonymous readers.
    /// </summary>
    /// <param name="tag">The hashtag, without the <c>#</c>; a leading <c>#</c> is removed.</param>
    /// <param name="parameters">Which posts, or <see langword="null"/> (the default) for all.</param>
    /// <param name="paging">Which page, or <see langword="null"/> (the default) for the newest.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The page of posts.</returns>
    /// <exception cref="ArgumentException"><paramref name="tag"/> is empty.</exception>
    /// <exception cref="MastodonNotFoundException">
    /// GoToSocial knows no such hashtag: it answers 404 for a hashtag no post on it has carried,
    /// where Mastodon answers with an empty page.
    /// </exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Page<Status>> GetHashtagAsync(
        string tag, HashtagTimelineParameters? parameters = null, Paging? paging = null,
        CancellationToken cancellationToken = default) {
        ArgumentNullException.ThrowIfNull(tag);

        var name = tag.StartsWith('#') ? tag[1..] : tag;
        ArgumentException.ThrowIfNullOrEmpty(name, nameof(tag));

        var query = new QueryBuilder();
        parameters?.AddTo(query);

        return GetPageAsync($"{TimelinesPath}/tag/{Uri.EscapeDataString(name)}", query, paging, cancellationToken);
    }

    /// <summary>
    /// Gets a page of a list's timeline (<c>GET /api/v1/timelines/list/:list_id</c>; lists are
    /// called custom feeds in Mastodon 5.0's interface): the posts of the accounts on the list.
    /// </summary>
    /// <param name="listId">The list's ID.</param>
    /// <param name="paging">Which page, or <see langword="null"/> (the default) for the newest.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The page of posts.</returns>
    /// <exception cref="ArgumentException"><paramref name="listId"/> is empty.</exception>
    /// <exception cref="MastodonNotFoundException">The user has no list with that ID.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Page<Status>> GetListAsync(
        string listId, Paging? paging = null, CancellationToken cancellationToken = default) {
        ArgumentException.ThrowIfNullOrEmpty(listId);

        return GetPageAsync(
            $"{TimelinesPath}/list/{Uri.EscapeDataString(listId)}", new QueryBuilder(), paging, cancellationToken);
    }

    /// <summary>
    /// Gets a page of the posts that share a trending link (<c>GET /api/v1/timelines/link</c>).
    /// Mastodon 4.3 (<see cref="Servers.ServerFeature.LinkTimeline"/>).
    /// </summary>
    /// <param name="url">
    /// The link's address, as the trending link's preview card gives it; it is sent as it was
    /// written.
    /// </param>
    /// <param name="paging">Which page, or <see langword="null"/> (the default) for the newest.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The page of posts.</returns>
    /// <exception cref="ArgumentException"><paramref name="url"/> is not an absolute URI.</exception>
    /// <exception cref="MastodonNotFoundException">The link is not trending on the server.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Page<Status>> GetLinkAsync(
        Uri url, Paging? paging = null, CancellationToken cancellationToken = default) {
        ArgumentNullException.ThrowIfNull(url);

        if (!url.IsAbsoluteUri) {
            throw new ArgumentException("The link must be an absolute URI.", nameof(url));
        }

        var query = new QueryBuilder().Add(nameof(url), url.OriginalString);

        return GetPageAsync(TimelinesPath + "/link", query, paging, cancellationToken);
    }

    /// <summary>
    /// Gets a page of Akkoma's bubble timeline (<c>GET /api/v1/timelines/bubble</c>): the public
    /// posts of the server and of the few servers close to it that its administrators chose. Not
    /// Mastodon's (<see cref="Servers.ServerFeature.BubbleTimeline"/>); a server without it
    /// answers with a <see cref="MastodonNotFoundException"/>.
    /// </summary>
    /// <param name="paging">Which page, or <see langword="null"/> (the default) for the newest.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The page of posts.</returns>
    /// <exception cref="MastodonUnauthorizedException">
    /// The client has no token, or the token is no longer valid, and the server shows the bubble
    /// timeline to signed-in users only.
    /// </exception>
    /// <exception cref="MastodonNotFoundException">The server has no bubble timeline.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Page<Status>> GetBubbleAsync(Paging? paging = null, CancellationToken cancellationToken = default) =>
        GetPageAsync(TimelinesPath + "/bubble", new QueryBuilder(), paging, cancellationToken);

    /// <summary>
    /// Gets a page of the posts the user favorited (likes, in Mastodon 5.0's interface), most
    /// recently favorited first. The pages go by IDs of the server's own, not the posts' IDs: take
    /// the next page from <see cref="Page{T}.Next"/>.
    /// </summary>
    /// <param name="paging">Which page, or <see langword="null"/> (the default) for the newest.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The page of posts.</returns>
    /// <exception cref="MastodonUnauthorizedException">The client has no token, or the token is no longer valid.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Page<Status>> GetFavoritesAsync(Paging? paging = null, CancellationToken cancellationToken = default) =>
        GetPageAsync("/api/v1/" + WireNames.Favorites, new QueryBuilder(), paging, cancellationToken);

    /// <summary>
    /// Gets a page of the posts the user bookmarked (<c>GET /api/v1/bookmarks</c>; saved posts, in
    /// Mastodon 5.0's interface), most recently bookmarked first. Mastodon 3.1
    /// (<see cref="Servers.ServerFeature.Bookmarks"/>). The pages go by IDs of the server's own,
    /// not the posts' IDs: take the next page from <see cref="Page{T}.Next"/>.
    /// </summary>
    /// <param name="paging">Which page, or <see langword="null"/> (the default) for the newest.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The page of posts.</returns>
    /// <exception cref="MastodonUnauthorizedException">The client has no token, or the token is no longer valid.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Page<Status>> GetBookmarksAsync(Paging? paging = null, CancellationToken cancellationToken = default) =>
        GetPageAsync("/api/v1/bookmarks", new QueryBuilder(), paging, cancellationToken);

    private Task<Page<Status>> GetPageAsync(
        string path, QueryBuilder query, Paging? paging, CancellationToken cancellationToken) {
        paging?.AddTo(query);

        return client.Http.GetPageAsync(path, query, MastodonJsonContext.Default.IReadOnlyListStatus, cancellationToken);
    }
}
