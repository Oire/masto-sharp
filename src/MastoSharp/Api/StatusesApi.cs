using System.Globalization;
using Oire.MastoSharp.Http;
using Oire.MastoSharp.Json;
using Oire.MastoSharp.Models;
using Oire.MastoSharp.Servers;

namespace Oire.MastoSharp.Api;

/// <summary>
/// Statuses (posts): reading, posting and scheduling, editing and their history and source,
/// deleting, the everyday actions (reblogging, which Mastodon's interface calls boosting;
/// favoriting, which Mastodon 5.0's interface calls liking; bookmarking, which it calls saving;
/// pinning, and muting a conversation), translation, quotes and their policy, who reblogged or
/// favorited a status, and its thread. Reached through <see cref="MastodonClient.Statuses"/>.
/// </summary>
public sealed class StatusesApi {
    private const string StatusesPath = "/api/v1/statuses";
    private const string IdempotencyKeyHeader = "Idempotency-Key";

    private readonly MastodonClient client;

    internal StatusesApi(MastodonClient client) => this.client = client;

    /// <summary>Gets one status (<c>GET /api/v1/statuses/:id</c>).</summary>
    /// <param name="id">The status's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The status.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonNotFoundException">
    /// There is no such status, or the user may not see it.
    /// </exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Status> GetAsync(string id, CancellationToken cancellationToken = default) =>
        client.Http.GetAsync(StatusPath(id), query: null, MastodonJsonContext.Default.Status, cancellationToken);

    /// <summary>
    /// Gets several statuses at once (<c>GET /api/v1/statuses</c>). Mastodon 4.3
    /// (<see cref="Servers.ServerFeature.MultipleAccountsAndStatuses"/>).
    /// </summary>
    /// <param name="ids">The statuses' IDs. When it is empty, nothing is sent and the list is empty.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>
    /// The statuses the user may see; a status that does not exist or that the user may not see is
    /// left out.
    /// </returns>
    /// <exception cref="MastodonException">The request failed.</exception>
    public async Task<IReadOnlyList<Status>> GetManyAsync(
        IReadOnlyList<string> ids, CancellationToken cancellationToken = default) {
        ArgumentNullException.ThrowIfNull(ids);

        if (ids.Count == 0) {
            return [];
        }

        var query = new QueryBuilder().AddArray("Id", ids);

        return await client.Http
            .GetAsync(StatusesPath, query, MastodonJsonContext.Default.IReadOnlyListStatus, cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>Posts a status now (<c>POST /api/v1/statuses</c>).</summary>
    /// <remarks>
    /// Posting is idempotent by <see cref="PostStatusParameters.IdempotencyKey"/>, sent as the
    /// <c>Idempotency-Key</c> header: without one, each call sends a new key. A caller that retries
    /// after a <see cref="MastodonConnectionException"/> passes the same key each time, so the
    /// server does not post the status twice.
    /// </remarks>
    /// <param name="parameters">The status.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The posted status.</returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="parameters"/> has no text, media or poll, or has both media and a poll.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <see cref="PostStatusParameters.ExpiresIn"/> is under a second.
    /// </exception>
    /// <exception cref="MastodonValidationException">
    /// The server refused the status, such as a text over its character limit, with the details.
    /// </exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public async Task<Status> PostAsync(PostStatusParameters parameters, CancellationToken cancellationToken = default) {
        ArgumentNullException.ThrowIfNull(parameters);
        parameters.Validate(nameof(parameters));
        var quoteAsQuoteId = await QuotesAsQuoteIdAsync(parameters, cancellationToken).ConfigureAwait(false);

        return await client.Http.SendJsonAsync(
            HttpMethod.Post, StatusesPath, parameters.ToBody(scheduledAt: null, quoteAsQuoteId),
            InternalJsonContext.Default.PostStatusBody, MastodonJsonContext.Default.Status, cancellationToken,
            IdempotencyHeaders(parameters)).ConfigureAwait(false);
    }

    /// <summary>
    /// Schedules a status to be posted later (<c>POST /api/v1/statuses</c> with
    /// <c>scheduled_at</c>). Mastodon 2.7 (<see cref="Servers.ServerFeature.ScheduledStatuses"/>).
    /// </summary>
    /// <remarks>
    /// A separate method from <see cref="PostAsync"/>, because the server answers a scheduled
    /// post with a <see cref="ScheduledStatus"/> instead of a <see cref="Status"/>. Idempotent by
    /// <see cref="PostStatusParameters.IdempotencyKey"/>, like <see cref="PostAsync"/>.
    /// </remarks>
    /// <param name="parameters">The status.</param>
    /// <param name="at">
    /// When to post it, sent in UTC. Mastodon refuses a time less than five minutes ahead.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The scheduled status.</returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="parameters"/> has no text, media or poll, or has both media and a poll.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <see cref="PostStatusParameters.ExpiresIn"/> is under a second.
    /// </exception>
    /// <exception cref="MastodonValidationException">
    /// The server refused the status or the time, with the details.
    /// </exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public async Task<ScheduledStatus> ScheduleAsync(
        PostStatusParameters parameters, DateTimeOffset at, CancellationToken cancellationToken = default) {
        ArgumentNullException.ThrowIfNull(parameters);
        parameters.Validate(nameof(parameters));
        var quoteAsQuoteId = await QuotesAsQuoteIdAsync(parameters, cancellationToken).ConfigureAwait(false);

        return await client.Http.SendJsonAsync(
            HttpMethod.Post, StatusesPath, parameters.ToBody(at.ToUniversalTime(), quoteAsQuoteId),
            InternalJsonContext.Default.PostStatusBody, MastodonJsonContext.Default.ScheduledStatus,
            cancellationToken, IdempotencyHeaders(parameters)).ConfigureAwait(false);
    }

    /// <summary>
    /// Deletes one of the user's statuses (<c>DELETE /api/v1/statuses/:id</c>).
    /// </summary>
    /// <param name="id">The status's ID.</param>
    /// <param name="deleteMedia">
    /// Whether to delete its media at once (<c>delete_media</c>, sent only when
    /// <see langword="true"/>). By default the server keeps the media for about a day, so that
    /// "delete and redraft" can attach it again. Mastodon 4.4
    /// (<see cref="Servers.ServerFeature.DeleteMedia"/>).
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>
    /// The deleted status, with its source in <see cref="Status.Text"/> (and, on some servers, an
    /// empty <see cref="Status.Content"/>), for "delete and redraft".
    /// </returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonNotFoundException">The user has no status with that ID.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Status> DeleteAsync(string id, bool deleteMedia = false, CancellationToken cancellationToken = default) {
        var path = StatusPath(id);
        var query = new QueryBuilder().Add(nameof(deleteMedia), deleteMedia ? true : null);

        return client.Http.SendAsync(
            HttpMethod.Delete, path, query, content: null, MastodonJsonContext.Default.Status, cancellationToken);
    }

    /// <summary>
    /// Reblogs (boosts) a status (<c>POST /api/v1/statuses/:id/reblog</c>).
    /// </summary>
    /// <param name="id">The status's ID.</param>
    /// <param name="visibility">
    /// Who sees the reblog (<c>visibility</c>: <see cref="StatusVisibility.Public"/>,
    /// <see cref="StatusVisibility.Unlisted"/> or <see cref="StatusVisibility.Private"/>), or
    /// <see langword="null"/> (the default) for public.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The reblog: a status of the user's whose <see cref="Status.Reblog"/> is the reblogged one.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonNotFoundException">There is no such status, or the user may not see it.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Status> ReblogAsync(
        string id, StatusVisibility? visibility = null, CancellationToken cancellationToken = default) {
        var path = StatusPath(id) + "/reblog";

        return visibility is { } chosen
            ? client.Http.SendJsonAsync(
                HttpMethod.Post, path, new ReblogBody { Visibility = chosen }, InternalJsonContext.Default.ReblogBody,
                MastodonJsonContext.Default.Status, cancellationToken)
            : PostActionAsync(path, cancellationToken);
    }

    /// <summary>
    /// Undoes the user's reblog of a status (<c>POST /api/v1/statuses/:id/unreblog</c>).
    /// </summary>
    /// <param name="id">The ID of the reblogged status, not the reblog's.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The status, no longer reblogged by the user.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonNotFoundException">There is no such status, or the user may not see it.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Status> UnreblogAsync(string id, CancellationToken cancellationToken = default) =>
        PostActionAsync(StatusPath(id) + "/unreblog", cancellationToken);

    /// <summary>
    /// Favorites a status (likes it, in Mastodon 5.0's interface; <c>POST /api/v1/statuses/:id/…</c>,
    /// with the word spelled the British way, as the server knows it).
    /// </summary>
    /// <param name="id">The status's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The status, favorited by the user.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonNotFoundException">There is no such status, or the user may not see it.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Status> FavoriteAsync(string id, CancellationToken cancellationToken = default) =>
        PostActionAsync($"{StatusPath(id)}/{WireNames.Favorite}", cancellationToken);

    /// <summary>
    /// Undoes the user's favorite of a status (<c>POST /api/v1/statuses/:id/un…</c>, with the word
    /// spelled the British way, as the server knows it).
    /// </summary>
    /// <param name="id">The status's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The status, no longer favorited by the user.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonNotFoundException">There is no such status, or the user may not see it.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Status> UnfavoriteAsync(string id, CancellationToken cancellationToken = default) =>
        PostActionAsync($"{StatusPath(id)}/{WireNames.Unfavorite}", cancellationToken);

    /// <summary>
    /// Bookmarks a status (saves it, in Mastodon 5.0's interface;
    /// <c>POST /api/v1/statuses/:id/bookmark</c>). Mastodon 3.1
    /// (<see cref="Servers.ServerFeature.Bookmarks"/>).
    /// </summary>
    /// <param name="id">The status's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The status, bookmarked by the user.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonNotFoundException">There is no such status, or the user may not see it.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Status> BookmarkAsync(string id, CancellationToken cancellationToken = default) =>
        PostActionAsync(StatusPath(id) + "/bookmark", cancellationToken);

    /// <summary>
    /// Removes a status from the user's bookmarks (<c>POST /api/v1/statuses/:id/unbookmark</c>).
    /// Mastodon 3.1 (<see cref="Servers.ServerFeature.Bookmarks"/>).
    /// </summary>
    /// <param name="id">The status's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The status, no longer bookmarked by the user.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonNotFoundException">There is no such status, or the user may not see it.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Status> UnbookmarkAsync(string id, CancellationToken cancellationToken = default) =>
        PostActionAsync(StatusPath(id) + "/unbookmark", cancellationToken);

    /// <summary>
    /// Gets a page of the accounts that reblogged a status
    /// (<c>GET /api/v1/statuses/:id/reblogged_by</c>). The pages go by IDs of the server's own,
    /// not the accounts' IDs: take the next page from <see cref="Page{T}.Next"/>.
    /// </summary>
    /// <param name="id">The status's ID.</param>
    /// <param name="paging">
    /// Which page, or <see langword="null"/> (the default) for the newest. Mastodon returns 40
    /// accounts by default, and at most 80.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The page of accounts.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonNotFoundException">There is no such status, or the user may not see it.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Page<Account>> GetRebloggedByAsync(
        string id, Paging? paging = null, CancellationToken cancellationToken = default) =>
        GetAccountsPageAsync(StatusPath(id) + "/reblogged_by", paging, cancellationToken);

    /// <summary>
    /// Gets a page of the accounts that favorited a status (<c>GET /api/v1/statuses/:id/…_by</c>,
    /// with the word spelled the British way, as the server knows it). The pages go by IDs of the server's own, not the accounts' IDs: take the next page from
    /// <see cref="Page{T}.Next"/>.
    /// </summary>
    /// <param name="id">The status's ID.</param>
    /// <param name="paging">
    /// Which page, or <see langword="null"/> (the default) for the newest. Mastodon returns 40
    /// accounts by default, and at most 80.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The page of accounts.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonNotFoundException">There is no such status, or the user may not see it.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Page<Account>> GetFavoritedByAsync(
        string id, Paging? paging = null, CancellationToken cancellationToken = default) =>
        GetAccountsPageAsync($"{StatusPath(id)}/{WireNames.FavoritedBy}", paging, cancellationToken);

    /// <summary>
    /// Gets a status's thread (<c>GET /api/v1/statuses/:id/context</c>): the statuses above it and
    /// the replies below it.
    /// </summary>
    /// <remarks>
    /// Mastodon answers an anonymous client with at most 40 ancestors and 60 descendants, 20
    /// levels deep, and a signed-in one with up to 4,096 of each. On Mastodon 4.5 and later
    /// (<see cref="Servers.ServerFeature.ContextAsyncRefresh"/>), reading the context may start a
    /// background search for remote replies the server lacks; then
    /// <see cref="StatusContext.AsyncRefresh"/> says so, and reading the context again after its
    /// <see cref="AsyncRefresh.RetryAfter"/> may bring more.
    /// </remarks>
    /// <param name="id">The status's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The status's ancestors and descendants.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonNotFoundException">There is no such status, or the user may not see it.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<StatusContext> GetContextAsync(string id, CancellationToken cancellationToken = default) =>
        client.Http.GetWithHeadersAsync(
            StatusPath(id) + "/context", query: null, MastodonJsonContext.Default.StatusContext,
            static (context, response) => AsyncRefreshHeader.Read(response) is { } refresh
                ? context with { AsyncRefresh = refresh }
                : context,
            cancellationToken);

    /// <summary>
    /// Gets where a background refresh stands (<c>GET /api/v1_alpha/async_refreshes/:id</c>), such
    /// as the search for remote replies that <see cref="GetContextAsync"/> reported in
    /// <see cref="StatusContext.AsyncRefresh"/>. Mastodon 4.5
    /// (<see cref="Servers.ServerFeature.ContextAsyncRefresh"/>); Mastodon marks the endpoint
    /// experimental, under <c>v1_alpha</c>.
    /// </summary>
    /// <param name="id">The refresh's <see cref="AsyncRefresh.Id"/>.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>
    /// The refresh, with its <see cref="AsyncRefresh.Status"/> and
    /// <see cref="AsyncRefresh.ResultCount"/>.
    /// </returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonNotFoundException">
    /// The server knows no such refresh (any more), or has no such endpoint.
    /// </exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public async Task<AsyncRefresh> GetAsyncRefreshAsync(string id, CancellationToken cancellationToken = default) {
        ArgumentException.ThrowIfNullOrEmpty(id);

        var wrapped = await client.Http
            .GetAsync(
                "/api/v1_alpha/async_refreshes/" + Uri.EscapeDataString(id), query: null,
                InternalJsonContext.Default.WrappedAsyncRefresh, cancellationToken)
            .ConfigureAwait(false);

        return wrapped.AsyncRefresh
            ?? throw new MastodonResponseException(
                "The response to GET /api/v1_alpha/async_refreshes/:id has no async_refresh.",
                System.Net.HttpStatusCode.OK, string.Empty, innerException: null);
    }

    /// <summary>
    /// Edits one of the user's statuses (<c>PUT /api/v1/statuses/:id</c>). Mastodon 3.5
    /// (<see cref="Servers.ServerFeature.Edit"/>).
    /// </summary>
    /// <remarks>
    /// The edit replaces the status: give its text, content warning, media and poll again, even
    /// those that do not change (<see cref="EditStatusParameters"/>). Media already attached to
    /// the status is described, or given a new focal point, here, through
    /// <see cref="EditStatusParameters.MediaAttributes"/>, not through
    /// <see cref="MediaApi.UpdateAsync"/>.
    /// </remarks>
    /// <param name="id">The status's ID.</param>
    /// <param name="parameters">The status's new version.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The edited status, with its <see cref="Status.EditedAt"/>.</returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="id"/> is empty; <paramref name="parameters"/> has no text, media or poll,
    /// has both media and a poll, or has media attributes without an ID, for media not in
    /// <see cref="EditStatusParameters.MediaIds"/>, or with a focal point outside -1.0 to 1.0; or
    /// a media attribute's description is empty or white space while
    /// <see cref="MastodonClientOptions.RequireMediaDescriptions"/> is on.
    /// </exception>
    /// <exception cref="MastodonNotFoundException">The user has no status with that ID.</exception>
    /// <exception cref="MastodonValidationException">The server refused the edit, with the details.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Status> EditAsync(
        string id, EditStatusParameters parameters, CancellationToken cancellationToken = default) {
        var path = StatusPath(id);
        ArgumentNullException.ThrowIfNull(parameters);
        parameters.Validate(nameof(parameters), client.Options.RequireMediaDescriptions);

        return client.Http.SendJsonAsync(
            HttpMethod.Put, path, parameters.ToBody(), InternalJsonContext.Default.EditStatusBody,
            MastodonJsonContext.Default.Status, cancellationToken);
    }

    /// <summary>
    /// Gets a status's revisions (<c>GET /api/v1/statuses/:id/history</c>): its first version,
    /// each edit, and the current version. Mastodon 3.5 (<see cref="Servers.ServerFeature.Edit"/>).
    /// </summary>
    /// <param name="id">The status's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The revisions, the oldest first; one for a status never edited.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonNotFoundException">There is no such status, or the user may not see it.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<IReadOnlyList<StatusEdit>> GetHistoryAsync(string id, CancellationToken cancellationToken = default) =>
        client.Http.GetAsync(
            StatusPath(id) + "/history", query: null, MastodonJsonContext.Default.IReadOnlyListStatusEdit,
            cancellationToken);

    /// <summary>
    /// Gets the source of one of the user's statuses (<c>GET /api/v1/statuses/:id/source</c>):
    /// its text and content warning as written, to edit them. Mastodon 3.5
    /// (<see cref="Servers.ServerFeature.Edit"/>).
    /// </summary>
    /// <param name="id">The status's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>
    /// The source, with the format it was written in (<see cref="StatusSource.ContentType"/>) on
    /// servers that send one.
    /// </returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonNotFoundException">The user has no status with that ID.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<StatusSource> GetSourceAsync(string id, CancellationToken cancellationToken = default) =>
        client.Http.GetAsync(
            StatusPath(id) + "/source", query: null, MastodonJsonContext.Default.StatusSource, cancellationToken);

    /// <summary>
    /// Translates a status through the server's translation service
    /// (<c>POST /api/v1/statuses/:id/translate</c>). Mastodon 4.0
    /// (<see cref="Servers.ServerFeature.Translation"/>); the instance document's
    /// <see cref="InstanceTranslationConfiguration.Enabled"/> says whether the server has a
    /// service, and <see cref="InstanceApi.GetTranslationLanguagesAsync"/> which languages it
    /// translates.
    /// </summary>
    /// <param name="id">The status's ID. Only public and unlisted statuses can be translated.</param>
    /// <param name="language">
    /// The language to translate into, an ISO 639 code such as <c>de</c> (<c>lang</c>), or
    /// <see langword="null"/> (the default) for the user's interface language, else the server's.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The translation, with the language the server found the status written in.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonForbiddenException">The status may not be translated (it is private or direct).</exception>
    /// <exception cref="MastodonNotFoundException">There is no such status, or the user may not see it.</exception>
    /// <exception cref="MastodonServerException">
    /// The server has no translation service, or the service failed (503).
    /// </exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<StatusTranslation> TranslateAsync(
        string id, string? language = null, CancellationToken cancellationToken = default) {
        var path = StatusPath(id) + "/translate";

        return string.IsNullOrEmpty(language)
            ? client.Http.SendAsync(
                HttpMethod.Post, path, query: null, content: null, MastodonJsonContext.Default.StatusTranslation,
                cancellationToken)
            : client.Http.SendJsonAsync(
                HttpMethod.Post, path, new TranslateBody { Lang = language }, InternalJsonContext.Default.TranslateBody,
                MastodonJsonContext.Default.StatusTranslation, cancellationToken);
    }

    /// <summary>
    /// Pins one of the user's statuses to the top of their profile
    /// (<c>POST /api/v1/statuses/:id/pin</c>). Mastodon pins public and unlisted statuses, and,
    /// since 3.5, private ones; a server limits how many a user may pin.
    /// </summary>
    /// <param name="id">The status's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The status, with <see cref="Status.Pinned"/> <see langword="true"/>.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonNotFoundException">The user has no status with that ID.</exception>
    /// <exception cref="MastodonValidationException">
    /// The status cannot be pinned (a direct status, someone else's, or one past the limit).
    /// </exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Status> PinAsync(string id, CancellationToken cancellationToken = default) =>
        PostActionAsync(StatusPath(id) + "/pin", cancellationToken);

    /// <summary>
    /// Unpins one of the user's statuses from their profile (<c>POST /api/v1/statuses/:id/unpin</c>).
    /// </summary>
    /// <param name="id">The status's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The status, with <see cref="Status.Pinned"/> <see langword="false"/>.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonNotFoundException">The user has no status with that ID.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Status> UnpinAsync(string id, CancellationToken cancellationToken = default) =>
        PostActionAsync(StatusPath(id) + "/unpin", cancellationToken);

    /// <summary>
    /// Mutes the conversation a status belongs to (<c>POST /api/v1/statuses/:id/mute</c>), so its
    /// replies no longer bring notifications. The user must take part in the conversation.
    /// </summary>
    /// <param name="id">The ID of a status in the conversation.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The status, with <see cref="Status.Muted"/> <see langword="true"/>.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonNotFoundException">There is no such status, or the user may not see it.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Status> MuteConversationAsync(string id, CancellationToken cancellationToken = default) =>
        PostActionAsync(StatusPath(id) + "/mute", cancellationToken);

    /// <summary>
    /// Unmutes the conversation a status belongs to (<c>POST /api/v1/statuses/:id/unmute</c>).
    /// </summary>
    /// <param name="id">The ID of a status in the conversation.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The status, with <see cref="Status.Muted"/> <see langword="false"/>.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonNotFoundException">There is no such status, or the user may not see it.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Status> UnmuteConversationAsync(string id, CancellationToken cancellationToken = default) =>
        PostActionAsync(StatusPath(id) + "/unmute", cancellationToken);

    /// <summary>
    /// Gets a page of the statuses that quote one of the user's statuses
    /// (<c>GET /api/v1/statuses/:id/quotes</c>). Mastodon 4.5
    /// (<see cref="Servers.ServerFeature.QuotesWrite"/>). The pages go by IDs of the server's own,
    /// not the statuses' IDs: take the next page from <see cref="Page{T}.Next"/>.
    /// </summary>
    /// <param name="id">The quoted status's ID.</param>
    /// <param name="paging">
    /// Which page, or <see langword="null"/> (the default) for the newest. Mastodon returns 20
    /// statuses by default, and at most 40.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The page of quoting statuses, each with its <see cref="Status.Quote"/>.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonNotFoundException">There is no such status, or the user may not see it.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Page<Status>> GetQuotesAsync(
        string id, Paging? paging = null, CancellationToken cancellationToken = default) {
        var path = StatusPath(id) + "/quotes";
        var query = new QueryBuilder();
        paging?.AddTo(query);

        return client.Http.GetPageAsync(path, query, MastodonJsonContext.Default.IReadOnlyListStatus, cancellationToken);
    }

    /// <summary>
    /// Revokes a quote of one of the user's statuses
    /// (<c>POST /api/v1/statuses/:id/quotes/:quoting_status_id/revoke</c>): the quoting status
    /// stays, but no longer shows the user's. Mastodon 4.5
    /// (<see cref="Servers.ServerFeature.QuotesWrite"/>).
    /// </summary>
    /// <param name="id">The ID of the user's quoted status.</param>
    /// <param name="quotingStatusId">The ID of the status that quotes it.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>
    /// The quoting status, whose <see cref="Status.Quote"/> is now
    /// <see cref="QuoteState.Revoked"/>, without the quoted status.
    /// </returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> or <paramref name="quotingStatusId"/> is empty.</exception>
    /// <exception cref="MastodonForbiddenException">The quoted status is not the user's.</exception>
    /// <exception cref="MastodonNotFoundException">There is no such status or quote.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Status> RevokeQuoteAsync(
        string id, string quotingStatusId, CancellationToken cancellationToken = default) {
        var path = StatusPath(id);
        ArgumentException.ThrowIfNullOrEmpty(quotingStatusId);

        return PostActionAsync($"{path}/quotes/{Uri.EscapeDataString(quotingStatusId)}/revoke", cancellationToken);
    }

    /// <summary>
    /// Sets who may quote one of the user's statuses from now on
    /// (<c>PUT /api/v1/statuses/:id/interaction_policy</c>), without editing it. Past quotes stay.
    /// Mastodon 4.5 (<see cref="Servers.ServerFeature.QuotesWrite"/>).
    /// </summary>
    /// <param name="id">The status's ID.</param>
    /// <param name="policy">
    /// Who may quote it (<c>quote_approval_policy</c>). A private or direct status can be quoted
    /// by nobody whatever this says.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The status, with its new <see cref="Status.QuoteApproval"/>.</returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="id"/> is empty, or <paramref name="policy"/> has no value.
    /// </exception>
    /// <exception cref="MastodonNotFoundException">The user has no status with that ID.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Status> SetQuotePolicyAsync(
        string id, QuoteApprovalPolicy policy, CancellationToken cancellationToken = default) {
        var path = StatusPath(id) + "/interaction_policy";

        if (policy.Value is null) {
            throw new ArgumentException("The quote policy has no value.", nameof(policy));
        }

        return client.Http.SendJsonAsync(
            HttpMethod.Put, path, new QuotePolicyBody { QuoteApprovalPolicy = policy },
            InternalJsonContext.Default.QuotePolicyBody, MastodonJsonContext.Default.Status, cancellationToken);
    }

    // Every method's ID parameter is named id, so the exception names the caller's parameter.
    private static string StatusPath(string id) {
        ArgumentException.ThrowIfNullOrEmpty(id);

        return $"{StatusesPath}/{Uri.EscapeDataString(id)}";
    }

    // The server is asked only for a quote, so a post without one never waits for detection. A
    // server that cannot be detected gets Mastodon's quoted_status_id, as any server not named does.
    private async Task<bool> QuotesAsQuoteIdAsync(PostStatusParameters parameters, CancellationToken cancellationToken) {
        if (string.IsNullOrEmpty(parameters.QuotedStatusId)) {
            return false;
        }

        try {
            return TakesQuoteId(await client.GetServerAsync(cancellationToken).ConfigureAwait(false));
        } catch (MastodonException) {
            return false;
        }
    }

    // Mitra, Fedibird, Friendica and Sharkey take a quote only as quote_id (their status
    // controllers). Pleroma 2.10.0 and Akkoma 3.18.0 added Mastodon's quoted_status_id and kept
    // quote_id as a deprecated alias (their StatusOperation), so they get quoted_status_id from
    // those versions on, and quote_id before them or when the version is unknown, which every
    // Pleroma and Akkoma with quotes takes. Every other server gets quoted_status_id.
    private static bool TakesQuoteId(ServerInfo server) {
        var software = server.Software;

        if (software == ServerSoftware.Pleroma) {
            return server.Version?.IsAtLeast(2, 10, 0) != true;
        }

        if (software == ServerSoftware.Akkoma) {
            return server.Version?.IsAtLeast(3, 18, 0) != true;
        }

        return software == ServerSoftware.Mitra || software == ServerSoftware.Fedibird
            || software == ServerSoftware.Friendica || software == ServerSoftware.Sharkey;
    }

    private static Dictionary<string, string> IdempotencyHeaders(PostStatusParameters parameters) =>
        new(StringComparer.OrdinalIgnoreCase) {
            [IdempotencyKeyHeader] = string.IsNullOrEmpty(parameters.IdempotencyKey)
                ? Guid.NewGuid().ToString("D", CultureInfo.InvariantCulture)
                : parameters.IdempotencyKey,
        };

    private Task<Status> PostActionAsync(string path, CancellationToken cancellationToken) =>
        client.Http.SendAsync(
            HttpMethod.Post, path, query: null, content: null, MastodonJsonContext.Default.Status, cancellationToken);

    private Task<Page<Account>> GetAccountsPageAsync(string path, Paging? paging, CancellationToken cancellationToken) {
        var query = new QueryBuilder();
        paging?.AddTo(query);

        return client.Http.GetPageAsync(path, query, MastodonJsonContext.Default.IReadOnlyListAccount, cancellationToken);
    }
}
