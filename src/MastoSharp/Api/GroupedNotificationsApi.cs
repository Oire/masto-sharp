using Oire.MastoSharp.Http;
using Oire.MastoSharp.Json;
using Oire.MastoSharp.Models;

namespace Oire.MastoSharp.Api;

/// <summary>
/// Grouped notifications (<c>/api/v2/notifications</c>): similar notifications (several people
/// favoriting one post, say) come as one group, grouped by the server, so that every client shows
/// the same groups. Mastodon 4.3, Pleroma 2.11
/// (<see cref="Servers.ServerFeature.GroupedNotifications"/>). Reached through
/// <see cref="MastodonClient.GroupedNotifications"/>.
/// </summary>
/// <remarks>
/// GoToSocial, Akkoma, Pleroma before 2.11 and the other servers have only the plain list,
/// <see cref="MastodonClient.Notifications"/>, and answer these methods with a 404, a
/// <see cref="MastodonNotFoundException"/>. On Mastodon 4.3 and Pleroma 2.11 and later, a client
/// reads its notifications view here, and the plain list where it wants single notifications (a
/// mentions view).
/// </remarks>
public sealed class GroupedNotificationsApi {
    private const string NotificationsPath = "/api/v2/notifications";

    private readonly MastodonClient client;

    internal GroupedNotificationsApi(MastodonClient client) => this.client = client;

    /// <summary>
    /// Gets a page of the user's notification groups (<c>GET /api/v2/notifications</c>), newest
    /// first, with the accounts and posts they refer to.
    /// </summary>
    /// <param name="parameters">
    /// Which groups, and how to send their accounts, or <see langword="null"/> (the default) for
    /// all, in full.
    /// </param>
    /// <param name="paging">
    /// Which page, or <see langword="null"/> (the default) for the newest. The IDs are notification
    /// IDs; <see cref="Paging.Limit"/> counts groups.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>
    /// The page, with <see cref="GroupedNotificationsResults.Next"/> and
    /// <see cref="GroupedNotificationsResults.Previous"/> read from the <c>Link</c> header.
    /// </returns>
    /// <exception cref="MastodonNotFoundException">The server has no grouped notifications.</exception>
    /// <exception cref="MastodonUnauthorizedException">The client has no token, or the token is no longer valid.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public async Task<GroupedNotificationsResults> GetAsync(
        GroupedNotificationParameters? parameters = null, Paging? paging = null,
        CancellationToken cancellationToken = default) {
        var query = new QueryBuilder();
        parameters?.AddTo(query);
        paging?.AddTo(query);

        var (results, next, previous) = await client.Http
            .GetWithPagingAsync(
                NotificationsPath, query, MastodonJsonContext.Default.GroupedNotificationsResults, cancellationToken)
            .ConfigureAwait(false);

        return results with { Next = next, Previous = previous };
    }

    /// <summary>
    /// Gets one notification group (<c>GET /api/v2/notifications/:group_key</c>), with the
    /// accounts and the post it refers to.
    /// </summary>
    /// <param name="groupKey">The group's key (<see cref="NotificationGroup.GroupKey"/>).</param>
    /// <param name="supportedTypes">
    /// The types the client can show (<c>supported_types[]</c>): a group of another type then
    /// comes with a <see cref="NotificationGroup.Fallback"/> where the server has one. Empty or
    /// <see langword="null"/> (the default) for no fallback. Mastodon 4.6
    /// (<see cref="Servers.ServerFeature.NotificationSupportedTypes"/>).
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The results, with the one group.</returns>
    /// <exception cref="ArgumentException"><paramref name="groupKey"/> is empty.</exception>
    /// <exception cref="MastodonNotFoundException">The user has no such group.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<GroupedNotificationsResults> GetGroupAsync(
        string groupKey, IReadOnlyList<NotificationType>? supportedTypes = null,
        CancellationToken cancellationToken = default) {
        ArgumentException.ThrowIfNullOrEmpty(groupKey);

        var query = new QueryBuilder().AddArray(nameof(supportedTypes), supportedTypes);

        return client.Http.GetAsync(
            GroupPath(groupKey), query, MastodonJsonContext.Default.GroupedNotificationsResults, cancellationToken);
    }

    /// <summary>
    /// Dismisses every notification of a group (<c>POST /api/v2/notifications/:group_key/dismiss</c>).
    /// </summary>
    /// <param name="groupKey">The group's key (<see cref="NotificationGroup.GroupKey"/>).</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A task that completes when the server has dismissed them.</returns>
    /// <exception cref="ArgumentException"><paramref name="groupKey"/> is empty.</exception>
    /// <exception cref="MastodonException">The request failed.</exception>
    public Task DismissGroupAsync(string groupKey, CancellationToken cancellationToken = default) {
        ArgumentException.ThrowIfNullOrEmpty(groupKey);

        return client.Http.SendAsync(
            HttpMethod.Post, GroupPath(groupKey) + "/dismiss", query: null, content: null, cancellationToken);
    }

    /// <summary>
    /// Gets every account in a group (<c>GET /api/v2/notifications/:group_key/accounts</c>), not
    /// only the sample the group names.
    /// </summary>
    /// <param name="groupKey">The group's key (<see cref="NotificationGroup.GroupKey"/>).</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The accounts.</returns>
    /// <exception cref="ArgumentException"><paramref name="groupKey"/> is empty.</exception>
    /// <exception cref="MastodonNotFoundException">The user has no such group.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<IReadOnlyList<Account>> GetGroupAccountsAsync(
        string groupKey, CancellationToken cancellationToken = default) {
        ArgumentException.ThrowIfNullOrEmpty(groupKey);

        return client.Http.GetAsync(
            GroupPath(groupKey) + "/accounts", query: null, MastodonJsonContext.Default.IReadOnlyListAccount,
            cancellationToken);
    }

    /// <summary>
    /// Counts the user's unread notification groups (<c>GET /api/v2/notifications/unread_count</c>):
    /// those with notifications newer than the notifications read marker, up to a limit.
    /// </summary>
    /// <param name="parameters">
    /// Which groups to count, and the most to count, or <see langword="null"/> (the default) for
    /// the server's defaults.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The number of unread groups, at most the limit.</returns>
    /// <exception cref="MastodonNotFoundException">The server has no grouped notifications.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public async Task<int> GetUnreadCountAsync(
        GroupedUnreadCountParameters? parameters = null, CancellationToken cancellationToken = default) {
        var query = new QueryBuilder();
        parameters?.AddTo(query);

        var count = await client.Http
            .GetAsync(NotificationsPath + "/unread_count", query, InternalJsonContext.Default.UnreadCount,
                cancellationToken)
            .ConfigureAwait(false);

        return count.Count;
    }

    private static string GroupPath(string groupKey) => $"{NotificationsPath}/{Uri.EscapeDataString(groupKey)}";
}
