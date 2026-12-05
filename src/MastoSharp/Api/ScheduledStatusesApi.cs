using Oire.MastoSharp.Http;
using Oire.MastoSharp.Json;
using Oire.MastoSharp.Models;

namespace Oire.MastoSharp.Api;

/// <summary>
/// The user's scheduled statuses: listing them, moving one to another time, and canceling one.
/// Mastodon 2.7 (<see cref="Servers.ServerFeature.ScheduledStatuses"/>). A status is scheduled with
/// <see cref="StatusesApi.ScheduleAsync"/>. Reached through
/// <see cref="MastodonClient.ScheduledStatuses"/>.
/// </summary>
public sealed class ScheduledStatusesApi {
    private const string ScheduledStatusesPath = "/api/v1/scheduled_statuses";

    private readonly MastodonClient client;

    internal ScheduledStatusesApi(MastodonClient client) => this.client = client;

    /// <summary>
    /// Gets a page of the user's scheduled statuses (<c>GET /api/v1/scheduled_statuses</c>).
    /// </summary>
    /// <param name="paging">
    /// Which page, or <see langword="null"/> (the default) for the first. Mastodon returns 20
    /// scheduled statuses by default, and at most 40.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The page of scheduled statuses.</returns>
    /// <exception cref="MastodonUnauthorizedException">The client has no token, or the token is no longer valid.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<Page<ScheduledStatus>> GetAsync(Paging? paging = null, CancellationToken cancellationToken = default) {
        var query = new QueryBuilder();
        paging?.AddTo(query);

        return client.Http.GetPageAsync(
            ScheduledStatusesPath, query, MastodonJsonContext.Default.IReadOnlyListScheduledStatus, cancellationToken);
    }

    /// <summary>Gets one of the user's scheduled statuses (<c>GET /api/v1/scheduled_statuses/:id</c>).</summary>
    /// <param name="id">The scheduled status's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The scheduled status.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonNotFoundException">
    /// The user has no scheduled status with that ID (it may have been posted already).
    /// </exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<ScheduledStatus> GetByIdAsync(string id, CancellationToken cancellationToken = default) =>
        client.Http.GetAsync(ItemPath(id), query: null, MastodonJsonContext.Default.ScheduledStatus, cancellationToken);

    /// <summary>
    /// Moves one of the user's scheduled statuses to another time
    /// (<c>PUT /api/v1/scheduled_statuses/:id</c>).
    /// </summary>
    /// <param name="id">The scheduled status's ID.</param>
    /// <param name="at">
    /// When to post it, sent in UTC. Mastodon refuses a time less than five minutes ahead.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The scheduled status, with its new <see cref="ScheduledStatus.ScheduledAt"/>.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonNotFoundException">
    /// The user has no scheduled status with that ID (it may have been posted already).
    /// </exception>
    /// <exception cref="MastodonValidationException">The server refused the time, with the details.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<ScheduledStatus> RescheduleAsync(
        string id, DateTimeOffset at, CancellationToken cancellationToken = default) =>
        client.Http.SendJsonAsync(
            HttpMethod.Put, ItemPath(id), new RescheduleBody { ScheduledAt = at.ToUniversalTime() },
            InternalJsonContext.Default.RescheduleBody, MastodonJsonContext.Default.ScheduledStatus, cancellationToken);

    /// <summary>
    /// Cancels one of the user's scheduled statuses, which is then never posted
    /// (<c>DELETE /api/v1/scheduled_statuses/:id</c>).
    /// </summary>
    /// <param name="id">The scheduled status's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A task that completes once the scheduled status is canceled.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonNotFoundException">
    /// The user has no scheduled status with that ID (it may have been posted already).
    /// </exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task CancelAsync(string id, CancellationToken cancellationToken = default) =>
        client.Http.SendAsync(HttpMethod.Delete, ItemPath(id), query: null, content: null, cancellationToken);

    // Every method's ID parameter is named id, so the exception names the caller's parameter.
    private static string ItemPath(string id) {
        ArgumentException.ThrowIfNullOrEmpty(id);

        return $"{ScheduledStatusesPath}/{Uri.EscapeDataString(id)}";
    }
}
