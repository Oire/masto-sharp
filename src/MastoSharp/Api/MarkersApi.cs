using Oire.MastoSharp.Http;
using Oire.MastoSharp.Json;
using Oire.MastoSharp.Models;

namespace Oire.MastoSharp.Api;

/// <summary>
/// Read markers: where the user stopped reading the home timeline and the notifications, kept by
/// the server so that each of the user's clients can pick up there. Mastodon 3.0
/// (<see cref="Servers.ServerFeature.Markers"/>). Reached through <see cref="MastodonClient.Markers"/>.
/// </summary>
public sealed class MarkersApi {
    private const string MarkersPath = "/api/v1/markers";
    private const string HomeTimeline = "home";
    private const string NotificationsTimeline = "notifications";

    private readonly MastodonClient client;

    internal MarkersApi(MastodonClient client) => this.client = client;

    /// <summary>
    /// Gets the user's read markers (<c>GET /api/v1/markers</c>).
    /// </summary>
    /// <param name="home">Whether to get the home timeline's marker (the default).</param>
    /// <param name="notifications">Whether to get the notifications' marker (the default).</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>
    /// The markers asked for; a timeline not asked for, or without a saved marker, is
    /// <see langword="null"/>. When neither is asked for, nothing is sent and both are
    /// <see langword="null"/>.
    /// </returns>
    /// <exception cref="MastodonUnauthorizedException">The client has no token, or the token is no longer valid.</exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public async Task<TimelineMarkers> GetAsync(
        bool home = true, bool notifications = true, CancellationToken cancellationToken = default) {
        if (!home && !notifications) {
            return new TimelineMarkers();
        }

        List<string> timelines = [];

        if (home) {
            timelines.Add(HomeTimeline);
        }

        if (notifications) {
            timelines.Add(NotificationsTimeline);
        }

        var query = new QueryBuilder().AddArray("Timeline", timelines);

        return await client.Http
            .GetAsync(MarkersPath, query, MastodonJsonContext.Default.TimelineMarkers, cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Saves the user's read markers (<c>POST /api/v1/markers</c>): the last item read in the home
    /// timeline, in the notifications, or both.
    /// </summary>
    /// <remarks>
    /// When another client saves a marker at the same moment, the server answers 409 (Conflict),
    /// a <see cref="MastodonConflictException"/>: read the markers again with
    /// <see cref="GetAsync"/>, decide whether the position to save is still newer than the one
    /// saved (<see cref="MastodonId.Compare"/>), and save again if it is.
    /// </remarks>
    /// <param name="homeLastReadId">
    /// The ID of the last status read in the home timeline, or <see langword="null"/> to leave its
    /// marker as it is.
    /// </param>
    /// <param name="notificationsLastReadId">
    /// The ID of the last notification read, or <see langword="null"/> to leave its marker as it is.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The markers saved by this call, each with its new <see cref="Marker.Version"/>.</returns>
    /// <exception cref="ArgumentException">
    /// Both IDs are <see langword="null"/>, or one is empty.
    /// </exception>
    /// <exception cref="MastodonConflictException">
    /// Another client saved a marker at the same moment; read the markers again and retry.
    /// </exception>
    /// <exception cref="MastodonException">The request failed otherwise.</exception>
    public Task<TimelineMarkers> SaveAsync(
        string? homeLastReadId, string? notificationsLastReadId, CancellationToken cancellationToken = default) {
        if (homeLastReadId is null && notificationsLastReadId is null) {
            throw new ArgumentException(
                "At least one of the home and notifications positions must be given.", nameof(homeLastReadId));
        }

        if (homeLastReadId is { Length: 0 }) {
            throw new ArgumentException("The home timeline's last read ID is empty.", nameof(homeLastReadId));
        }

        if (notificationsLastReadId is { Length: 0 }) {
            throw new ArgumentException(
                "The notifications' last read ID is empty.", nameof(notificationsLastReadId));
        }

        var body = new SaveMarkersBody {
            Home = homeLastReadId is null ? null : new MarkerPositionBody { LastReadId = homeLastReadId },
            Notifications = notificationsLastReadId is null
                ? null
                : new MarkerPositionBody { LastReadId = notificationsLastReadId },
        };

        return client.Http.SendJsonAsync(
            HttpMethod.Post, MarkersPath, body, InternalJsonContext.Default.SaveMarkersBody,
            MastodonJsonContext.Default.TimelineMarkers, cancellationToken);
    }
}
