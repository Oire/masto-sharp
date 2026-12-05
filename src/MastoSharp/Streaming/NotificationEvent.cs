using Oire.MastoSharp.Models;

namespace Oire.MastoSharp.Streaming;

/// <summary>
/// A new notification (the <c>notification</c> event). Streaming delivers single notifications on
/// every server, grouped notifications included.
/// </summary>
public sealed record NotificationEvent: StreamEvent {
    /// <summary>Initializes the event.</summary>
    /// <param name="notification">The notification.</param>
    /// <param name="streams">The streams it came on (<see cref="StreamEvent.Streams"/>).</param>
    /// <exception cref="ArgumentNullException"><paramref name="notification"/> is <see langword="null"/>.</exception>
    public NotificationEvent(Notification notification, IReadOnlyList<string> streams) : base(streams) {
        ArgumentNullException.ThrowIfNull(notification);
        Notification = notification;
    }

    /// <summary>Gets the notification.</summary>
    public Notification Notification { get; }
}
