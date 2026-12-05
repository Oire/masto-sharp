using Oire.MastoSharp.Http;
using Oire.MastoSharp.Json;
using Oire.MastoSharp.Models;
using Oire.MastoSharp.Servers;

namespace Oire.MastoSharp.Api;

/// <summary>
/// Notifications, one by one (<c>/api/v1/notifications</c>), which every server has. Reached
/// through <see cref="MastodonClient.Notifications"/>.
/// </summary>
/// <remarks>
/// <para>
/// On Mastodon 4.3 and Pleroma 2.11 and later (<see cref="ServerFeature.GroupedNotifications"/>), a
/// notifications view reads <see cref="MastodonClient.GroupedNotifications"/> instead, and this
/// API serves where single notifications are wanted, such as a mentions view
/// (<see cref="NotificationParameters.Types"/> with <see cref="NotificationType.Mention"/>). Other
/// servers have only this one. Streaming delivers single notifications on every server.
/// </para>
/// <para>
/// The notification policy and the filtered notification requests it makes live here too, on
/// every server that has them (Mastodon 4.3, <see cref="Servers.ServerFeature.NotificationPolicy"/>),
/// whichever list a client reads.
/// </para>
/// </remarks>
public sealed class NotificationsApi {
    private const string NotificationsPath = "/api/v1/notifications";
    private const string PolicyPath = "/api/v2/notifications/policy";
    private const string RequestsPath = NotificationsPath + "/requests";
    private const string SharkeyNotificationPath = "/api/v1/notification";

    private readonly MastodonClient client;

    internal NotificationsApi(MastodonClient client) => this.client = client;

    /// <summary>
    /// Gets a page of the user's notifications (<c>GET /api/v1/notifications</c>), newest first.
    /// </summary>
    /// <param name="parameters">
    /// Which notifications, or <see langword="null"/> (the default) for all.
    /// </param>
    /// <param name="paging">Which page, or <see langword="null"/> (the default) for the newest.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The page of notifications.</returns>
    /// <exception cref="MastodonUnauthorizedException">The client has no token, or the token is no longer valid.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Page<Notification>> GetAsync(
        NotificationParameters? parameters = null, Paging? paging = null,
        CancellationToken cancellationToken = default) {
        var query = new QueryBuilder();
        parameters?.AddTo(query);
        paging?.AddTo(query);

        return client.Http.GetPageAsync(
            NotificationsPath, query, MastodonJsonContext.Default.IReadOnlyListNotification, cancellationToken);
    }

    /// <summary>Gets one notification (<c>GET /api/v1/notifications/:id</c>).</summary>
    /// <remarks>
    /// Sharkey serves it at <c>/api/v1/notification/:id</c> (singular), which the client uses
    /// there, from the server it talks to (<see cref="MastodonClient.GetServerAsync"/>, which
    /// detects it on the first call when <see cref="MastodonClientOptions.Server"/> was not given).
    /// When the server cannot be detected, the client uses Mastodon's path, and tries detecting
    /// again on the next call.
    /// </remarks>
    /// <param name="id">The notification's ID.</param>
    /// <param name="supportedTypes">
    /// The types the client can show (<c>supported_types[]</c>): a notification of another type
    /// then comes with a <see cref="Notification.Fallback"/> where the server has one. Empty or
    /// <see langword="null"/> (the default) for no fallback. Mastodon 4.6
    /// (<see cref="Servers.ServerFeature.NotificationSupportedTypes"/>).
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The notification.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonNotFoundException">The user has no notification with that ID.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public async Task<Notification> GetByIdAsync(
        string id, IReadOnlyList<NotificationType>? supportedTypes = null,
        CancellationToken cancellationToken = default) {
        ArgumentException.ThrowIfNullOrEmpty(id);

        var query = new QueryBuilder().AddArray(nameof(supportedTypes), supportedTypes);
        var path = await NotificationPathAsync(id, cancellationToken).ConfigureAwait(false);

        return await client.Http.GetAsync(path, query, MastodonJsonContext.Default.Notification, cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Dismisses one notification (<c>POST /api/v1/notifications/:id/dismiss</c>), removing it from
    /// the user's notifications.
    /// </summary>
    /// <remarks>
    /// Sharkey serves it at <c>/api/v1/notification/:id/dismiss</c> (singular), which the client
    /// uses there, from the server it talks to, as <see cref="GetByIdAsync"/> does.
    /// </remarks>
    /// <param name="id">The notification's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A task that completes when the server has dismissed it.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonNotFoundException">The user has no notification with that ID.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public async Task DismissAsync(string id, CancellationToken cancellationToken = default) {
        ArgumentException.ThrowIfNullOrEmpty(id);

        var path = await NotificationPathAsync(id, cancellationToken).ConfigureAwait(false);

        await client.Http.SendAsync(HttpMethod.Post, path + "/dismiss", query: null, content: null, cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Dismisses all of the user's notifications (<c>POST /api/v1/notifications/clear</c>).
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A task that completes when the server has dismissed them.</returns>
    /// <exception cref="MastodonUnauthorizedException">The client has no token, or the token is no longer valid.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task ClearAsync(CancellationToken cancellationToken = default) =>
        client.Http.SendAsync(
            HttpMethod.Post, NotificationsPath + "/clear", query: null, content: null, cancellationToken);

    /// <summary>
    /// Counts the user's unread notifications (<c>GET /api/v1/notifications/unread_count</c>):
    /// those newer than the notifications read marker, up to a limit. Mastodon 4.3
    /// (<see cref="Servers.ServerFeature.UnreadCount"/>).
    /// </summary>
    /// <param name="parameters">
    /// Which notifications to count, and the most to count, or <see langword="null"/> (the
    /// default) for the server's defaults.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The number of unread notifications, at most the limit.</returns>
    /// <exception cref="MastodonNotFoundException">The server has no unread count (before Mastodon 4.3).</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public async Task<int> GetUnreadCountAsync(
        UnreadCountParameters? parameters = null, CancellationToken cancellationToken = default) {
        var query = new QueryBuilder();
        parameters?.AddTo(query);

        var count = await client.Http
            .GetAsync(NotificationsPath + "/unread_count", query, InternalJsonContext.Default.UnreadCount,
                cancellationToken)
            .ConfigureAwait(false);

        return count.Count;
    }

    /// <summary>
    /// Gets the user's notification policy (<c>GET /api/v2/notifications/policy</c>): which
    /// notifications are shown, filtered or dropped, and how many filtered ones wait. Mastodon 4.3
    /// (<see cref="Servers.ServerFeature.NotificationPolicy"/>).
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The policy.</returns>
    /// <exception cref="MastodonNotFoundException">The server has no notification policy (before Mastodon 4.3).</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<NotificationPolicy> GetPolicyAsync(CancellationToken cancellationToken = default) =>
        client.Http.GetAsync(PolicyPath, query: null, MastodonJsonContext.Default.NotificationPolicy, cancellationToken);

    /// <summary>
    /// Changes the user's notification policy (<c>PATCH /api/v2/notifications/policy</c>). Mastodon
    /// 4.3 (<see cref="Servers.ServerFeature.NotificationPolicy"/>).
    /// </summary>
    /// <param name="parameters">The settings to change; a setting left <see langword="null"/> stays as it is.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The policy as it now is.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="parameters"/> changes nothing.</exception>
    /// <exception cref="MastodonNotFoundException">The server has no notification policy (before Mastodon 4.3).</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<NotificationPolicy> UpdatePolicyAsync(
        NotificationPolicyParameters parameters, CancellationToken cancellationToken = default) {
        ArgumentNullException.ThrowIfNull(parameters);

        var body = parameters.ToBody();

        if (body is {
            ForNotFollowing: null, ForNotFollowers: null, ForNewAccounts: null, ForPrivateMentions: null,
            ForLimitedAccounts: null,
        }) {
            throw new ArgumentException("The notification policy update changes nothing.", nameof(parameters));
        }

        return client.Http.SendJsonAsync(
            HttpMethod.Patch, PolicyPath, body, InternalJsonContext.Default.NotificationPolicyBody,
            MastodonJsonContext.Default.NotificationPolicy, cancellationToken);
    }

    /// <summary>
    /// Gets a page of the user's notification requests (<c>GET /api/v1/notifications/requests</c>):
    /// for each account, the notifications the policy filtered out. Mastodon 4.3
    /// (<see cref="Servers.ServerFeature.NotificationPolicy"/>).
    /// </summary>
    /// <remarks>
    /// The pages go by the requests' IDs: take the next page from <see cref="Page{T}.Next"/>. The
    /// notifications themselves are read with <see cref="GetAsync"/>, with
    /// <see cref="NotificationParameters.AccountId"/> set to the request's account and
    /// <see cref="NotificationParameters.IncludeFiltered"/> on.
    /// </remarks>
    /// <param name="paging">
    /// Which page, or <see langword="null"/> (the default) for the newest. Mastodon returns 40
    /// requests by default, and at most 80.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The page of requests.</returns>
    /// <exception cref="MastodonNotFoundException">The server has no notification requests (before Mastodon 4.3).</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Page<NotificationRequest>> GetRequestsAsync(
        Paging? paging = null, CancellationToken cancellationToken = default) {
        var query = new QueryBuilder();
        paging?.AddTo(query);

        return client.Http.GetPageAsync(
            RequestsPath, query, MastodonJsonContext.Default.IReadOnlyListNotificationRequest, cancellationToken);
    }

    /// <summary>
    /// Gets one notification request (<c>GET /api/v1/notifications/requests/:id</c>). Mastodon 4.3
    /// (<see cref="Servers.ServerFeature.NotificationPolicy"/>).
    /// </summary>
    /// <param name="id">The request's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The notification request.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonNotFoundException">The user has no notification request with that ID.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<NotificationRequest> GetRequestAsync(string id, CancellationToken cancellationToken = default) =>
        client.Http.GetAsync(
            RequestPath(id), query: null, MastodonJsonContext.Default.NotificationRequest, cancellationToken);

    /// <summary>
    /// Accepts one notification request (<c>POST /api/v1/notifications/requests/:id/accept</c>): its
    /// account's filtered notifications join the others, and its later ones are no longer
    /// filtered. Mastodon 4.3 (<see cref="Servers.ServerFeature.NotificationPolicy"/>).
    /// </summary>
    /// <remarks>
    /// The server merges the notifications in the background; <see cref="AreRequestsMergedAsync"/>
    /// and the stream's <see cref="Streaming.NotificationsMergedEvent"/> say when it is done.
    /// </remarks>
    /// <param name="id">The request's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A task that completes once the server has accepted it.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonNotFoundException">The user has no notification request with that ID.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task AcceptRequestAsync(string id, CancellationToken cancellationToken = default) =>
        client.Http.SendAsync(
            HttpMethod.Post, RequestPath(id) + "/accept", query: null, content: null, cancellationToken);

    /// <summary>
    /// Dismisses one notification request (<c>POST /api/v1/notifications/requests/:id/dismiss</c>):
    /// it is hidden, and no longer counts among the pending ones. Mastodon 4.3
    /// (<see cref="Servers.ServerFeature.NotificationPolicy"/>).
    /// </summary>
    /// <param name="id">The request's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A task that completes once the server has dismissed it.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonNotFoundException">The user has no notification request with that ID.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task DismissRequestAsync(string id, CancellationToken cancellationToken = default) =>
        client.Http.SendAsync(
            HttpMethod.Post, RequestPath(id) + "/dismiss", query: null, content: null, cancellationToken);

    /// <summary>
    /// Accepts several notification requests at once (<c>POST /api/v1/notifications/requests/accept</c>),
    /// as <see cref="AcceptRequestAsync"/> does one. Mastodon 4.3
    /// (<see cref="Servers.ServerFeature.NotificationPolicy"/>).
    /// </summary>
    /// <param name="ids">The requests' IDs; when there is none, nothing is sent.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A task that completes once the server has accepted them.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="ids"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">One of <paramref name="ids"/> is null or empty.</exception>
    /// <exception cref="MastodonException">The request failed.</exception>
    public Task AcceptRequestsAsync(IReadOnlyList<string> ids, CancellationToken cancellationToken = default) =>
        SendRequestIdsAsync(RequestsPath + "/accept", ids, cancellationToken);

    /// <summary>
    /// Dismisses several notification requests at once (<c>POST /api/v1/notifications/requests/dismiss</c>),
    /// as <see cref="DismissRequestAsync"/> does one. Mastodon 4.3
    /// (<see cref="Servers.ServerFeature.NotificationPolicy"/>).
    /// </summary>
    /// <param name="ids">The requests' IDs; when there is none, nothing is sent.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A task that completes once the server has dismissed them.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="ids"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">One of <paramref name="ids"/> is null or empty.</exception>
    /// <exception cref="MastodonException">The request failed.</exception>
    public Task DismissRequestsAsync(IReadOnlyList<string> ids, CancellationToken cancellationToken = default) =>
        SendRequestIdsAsync(RequestsPath + "/dismiss", ids, cancellationToken);

    /// <summary>
    /// Says whether the notifications of every accepted request have been merged into the others yet
    /// (<c>GET /api/v1/notifications/requests/merged</c>). Mastodon 4.3
    /// (<see cref="Servers.ServerFeature.NotificationPolicy"/>).
    /// </summary>
    /// <remarks>
    /// A client that reads notifications grouped waits for the merge before reading them again; on
    /// a stream, <see cref="Streaming.NotificationsMergedEvent"/> says the same without asking.
    /// </remarks>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns><see langword="true"/> once every accepted request is merged.</returns>
    /// <exception cref="MastodonNotFoundException">The server has no notification requests (before Mastodon 4.3).</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public async Task<bool> AreRequestsMergedAsync(CancellationToken cancellationToken = default) {
        var merged = await client.Http
            .GetAsync(RequestsPath + "/merged", query: null, InternalJsonContext.Default.NotificationRequestsMerged,
                cancellationToken)
            .ConfigureAwait(false);

        return merged.Merged;
    }

    private Task SendRequestIdsAsync(string path, IReadOnlyList<string> ids, CancellationToken cancellationToken) {
        ArgumentNullException.ThrowIfNull(ids);

        if (ids.Any(string.IsNullOrEmpty)) {
            throw new ArgumentException("A notification request ID is null or empty.", nameof(ids));
        }

        if (ids.Count == 0) {
            return Task.CompletedTask;
        }

        var content = MastodonHttp.CreateJsonContent(
            new NotificationRequestIdsBody { Id = ids }, InternalJsonContext.Default.NotificationRequestIdsBody);

        return client.Http.SendAsync(HttpMethod.Post, path, query: null, content, cancellationToken);
    }

    // Sharkey's Mastodon layer has the single notification at /api/v1/notification/:id, singular,
    // in every release (its endpoints/notifications.ts), while its list stays plural. A server that
    // cannot be detected gets Mastodon's plural path, which every other server serves.
    private async Task<string> NotificationPathAsync(string id, CancellationToken cancellationToken) {
        var path = await IsSharkeyAsync(cancellationToken).ConfigureAwait(false)
            ? SharkeyNotificationPath
            : NotificationsPath;

        return $"{path}/{Uri.EscapeDataString(id)}";
    }

    private async Task<bool> IsSharkeyAsync(CancellationToken cancellationToken) {
        try {
            var server = await client.GetServerAsync(cancellationToken).ConfigureAwait(false);

            return server.Software == ServerSoftware.Sharkey;
        } catch (MastodonException) {
            return false;
        }
    }

    // Every method's ID parameter is named id, so the exception names the caller's parameter.
    private static string RequestPath(string id) {
        ArgumentException.ThrowIfNullOrEmpty(id);

        return $"{RequestsPath}/{Uri.EscapeDataString(id)}";
    }
}
