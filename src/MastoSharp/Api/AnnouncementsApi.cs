using Oire.MastoSharp.Json;
using Oire.MastoSharp.Models;
using Oire.MastoSharp.Servers;

namespace Oire.MastoSharp.Api;

/// <summary>
/// Announcements: what the server's administrators publish to its users, marking one read, and
/// reacting to one with an emoji. Mastodon 3.1 (<see cref="ServerFeature.Announcements"/>).
/// Reached through <see cref="MastodonClient.Announcements"/>.
/// </summary>
/// <remarks>
/// The user stream delivers announcements as they are published, changed and deleted, and the
/// reactions to them (<see cref="Streaming.AnnouncementEvent"/>,
/// <see cref="Streaming.AnnouncementReactionEvent"/> and <see cref="Streaming.AnnouncementDeleteEvent"/>).
/// </remarks>
public sealed class AnnouncementsApi {
    private const string AnnouncementsPath = "/api/v1/announcements";

    private readonly MastodonClient client;

    internal AnnouncementsApi(MastodonClient client) => this.client = client;

    /// <summary>
    /// Gets the server's current announcements (<c>GET /api/v1/announcements</c>), oldest first.
    /// Mastodon returns every published announcement, those the user has dismissed included, each
    /// with <see cref="Announcement.Read"/> set; a client shows the unread ones.
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The announcements; empty when there are none.</returns>
    /// <exception cref="MastodonUnauthorizedException">The client has no token, or the token is no longer valid.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<IReadOnlyList<Announcement>> GetAllAsync(CancellationToken cancellationToken = default) =>
        client.Http.GetAsync(
            AnnouncementsPath, query: null, MastodonJsonContext.Default.IReadOnlyListAnnouncement, cancellationToken);

    /// <summary>
    /// Marks an announcement read for the user (<c>POST /api/v1/announcements/:id/dismiss</c>).
    /// Dismissing one already dismissed succeeds.
    /// </summary>
    /// <param name="id">The announcement's ID.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A task that completes once the announcement is marked read.</returns>
    /// <exception cref="ArgumentException"><paramref name="id"/> is empty.</exception>
    /// <exception cref="MastodonUnauthorizedException">The client has no token, or the token is no longer valid.</exception>
    /// <exception cref="MastodonNotFoundException">There is no published announcement with that ID.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task DismissAsync(string id, CancellationToken cancellationToken = default) =>
        client.Http.SendAsync(
            HttpMethod.Post, AnnouncementPath(id) + "/dismiss", query: null, content: null, cancellationToken);

    /// <summary>
    /// Reacts to an announcement with an emoji (<c>PUT /api/v1/announcements/:id/reactions/:name</c>).
    /// Reacting again with the same emoji succeeds.
    /// </summary>
    /// <remarks>
    /// On Mastodon 5.0 a server can turn reactions off
    /// (<see cref="ServerFeature.AnnouncementReactionsSwitch"/>): <see cref="Announcement.ReactionsAllowed"/>
    /// says so, and a reaction it refuses is a <see cref="MastodonBadRequestException"/>.
    /// </remarks>
    /// <param name="id">The announcement's ID.</param>
    /// <param name="name">
    /// The emoji: a Unicode emoji, or a custom emoji's shortcode without colons. It is escaped in
    /// the path.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A task that completes once the reaction is added.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="name"/> is null.</exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="id"/> is empty, or <paramref name="name"/> is empty or white space.
    /// </exception>
    /// <exception cref="MastodonBadRequestException">
    /// The server does not take reactions to announcements (Mastodon 5.0).
    /// </exception>
    /// <exception cref="MastodonUnauthorizedException">The client has no token, or the token is no longer valid.</exception>
    /// <exception cref="MastodonNotFoundException">There is no published announcement with that ID.</exception>
    /// <exception cref="MastodonValidationException">The name is not an emoji the server knows.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task AddReactionAsync(string id, string name, CancellationToken cancellationToken = default) =>
        client.Http.SendAsync(HttpMethod.Put, ReactionPath(id, name), query: null, content: null, cancellationToken);

    /// <summary>
    /// Removes the user's emoji reaction to an announcement
    /// (<c>DELETE /api/v1/announcements/:id/reactions/:name</c>). Removing a reaction the user has
    /// not added succeeds.
    /// </summary>
    /// <remarks>
    /// On Mastodon 5.0 a server can turn reactions off
    /// (<see cref="ServerFeature.AnnouncementReactionsSwitch"/>), and then refuses this too, with
    /// a <see cref="MastodonBadRequestException"/>.
    /// </remarks>
    /// <param name="id">The announcement's ID.</param>
    /// <param name="name">
    /// The emoji: a Unicode emoji, or a custom emoji's shortcode without colons. It is escaped in
    /// the path.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A task that completes once the reaction is removed.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="name"/> is null.</exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="id"/> is empty, or <paramref name="name"/> is empty or white space.
    /// </exception>
    /// <exception cref="MastodonBadRequestException">
    /// The server does not take reactions to announcements (Mastodon 5.0).
    /// </exception>
    /// <exception cref="MastodonUnauthorizedException">The client has no token, or the token is no longer valid.</exception>
    /// <exception cref="MastodonNotFoundException">There is no published announcement with that ID.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task RemoveReactionAsync(string id, string name, CancellationToken cancellationToken = default) =>
        client.Http.SendAsync(
            HttpMethod.Delete, ReactionPath(id, name), query: null, content: null, cancellationToken);

    private static string AnnouncementPath(string id) {
        ArgumentException.ThrowIfNullOrEmpty(id);

        return $"{AnnouncementsPath}/{Uri.EscapeDataString(id)}";
    }

    private static string ReactionPath(string id, string name) {
        var path = AnnouncementPath(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        return $"{path}/reactions/{Uri.EscapeDataString(name)}";
    }
}
