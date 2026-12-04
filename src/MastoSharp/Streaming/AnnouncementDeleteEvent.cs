namespace Oire.MastoSharp.Streaming;

/// <summary>
/// An announcement was deleted or unpublished (the <c>announcement.delete</c> event, on the user
/// stream), to remove it where it is shown. Mastodon 3.1
/// (<see cref="Servers.ServerFeature.Announcements"/>).
/// </summary>
public sealed record AnnouncementDeleteEvent: StreamEvent {
    /// <summary>Initializes the event.</summary>
    /// <param name="announcementId">The deleted announcement's ID.</param>
    /// <param name="streams">The streams it came on (<see cref="StreamEvent.Streams"/>).</param>
    /// <exception cref="ArgumentNullException"><paramref name="announcementId"/> is <see langword="null"/>.</exception>
    public AnnouncementDeleteEvent(string announcementId, IReadOnlyList<string> streams) : base(streams) {
        ArgumentNullException.ThrowIfNull(announcementId);
        AnnouncementId = announcementId;
    }

    /// <summary>Gets the deleted announcement's ID.</summary>
    public string AnnouncementId { get; }
}
