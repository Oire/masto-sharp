using Oire.MastoSharp.Models;

namespace Oire.MastoSharp.Streaming;

/// <summary>
/// An announcement was published or changed (the <c>announcement</c> event, on the user stream),
/// to show it or replace the one shown. Mastodon 3.1 (<see cref="Servers.ServerFeature.Announcements"/>).
/// </summary>
public sealed record AnnouncementEvent: StreamEvent {
    /// <summary>Initializes the event.</summary>
    /// <param name="announcement">The announcement.</param>
    /// <param name="streams">The streams it came on (<see cref="StreamEvent.Streams"/>).</param>
    /// <exception cref="ArgumentNullException"><paramref name="announcement"/> is <see langword="null"/>.</exception>
    public AnnouncementEvent(Announcement announcement, IReadOnlyList<string> streams) : base(streams) {
        ArgumentNullException.ThrowIfNull(announcement);
        Announcement = announcement;
    }

    /// <summary>
    /// Gets the announcement. Mastodon leaves out <see cref="Announcement.Read"/> here, and each
    /// reaction's <see cref="AnnouncementReaction.Me"/>, since the stream sends the same
    /// announcement to every user.
    /// </summary>
    public Announcement Announcement { get; }
}
