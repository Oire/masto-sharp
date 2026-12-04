using Oire.MastoSharp.Http;
using Oire.MastoSharp.Json;
using Oire.MastoSharp.Models;

namespace Oire.MastoSharp.Api;

/// <summary>
/// Notifications, one by one (<c>/api/v1/notifications</c>), which every server has. Reached
/// through <see cref="MastodonClient.Notifications"/>.
/// </summary>
/// <remarks>
/// On Mastodon 4.3 and later (<see cref="Servers.ServerFeature.GroupedNotifications"/>), a
/// notifications view reads <see cref="MastodonClient.GroupedNotifications"/> instead, and this
/// API serves where single notifications are wanted, such as a mentions view
/// (<see cref="NotificationParameters.Types"/> with <see cref="NotificationType.Mention"/>). Other
/// servers have only this one. Streaming delivers single notifications on every server.
/// </remarks>
public sealed class NotificationsApi {
    private const string NotificationsPath = "/api/v1/notifications";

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
    public Task<Notification> GetByIdAsync(
        string id, IReadOnlyList<NotificationType>? supportedTypes = null,
        CancellationToken cancellationToken = default) {
        ArgumentException.ThrowIfNullOrEmpty(id);

        var query = new QueryBuilder().AddArray(nameof(supportedTypes), supportedTypes);

        return client.Http.GetAsync(
            $"{NotificationsPath}/{Uri.EscapeDataString(id)}", query, MastodonJsonContext.Default.Notification,
            cancellationToken);
    }

    /// <summary>
    /// Dismisses one notification (<c>POST /api/v1/notifications/:id/dismiss</c>), removing it from
    /// the user's notifications.
    /// </summary>
    /// <param name="id">The notification's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A task that completes when the server has dismissed it.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonNotFoundException">The user has no notification with that ID.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task DismissAsync(string id, CancellationToken cancellationToken = default) {
        ArgumentException.ThrowIfNullOrEmpty(id);

        return client.Http.SendAsync(
            HttpMethod.Post, $"{NotificationsPath}/{Uri.EscapeDataString(id)}/dismiss", query: null, content: null,
            cancellationToken);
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
}
