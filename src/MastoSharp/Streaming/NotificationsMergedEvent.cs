namespace Oire.MastoSharp.Streaming;

/// <summary>
/// Notifications the user had filtered out were accepted and merged into the others (the
/// <c>notifications_merged</c> event): a client showing grouped notifications fetches them again.
/// Mastodon 4.3 (<see cref="Servers.ServerFeature.NotificationPolicy"/>).
/// </summary>
public sealed record NotificationsMergedEvent: StreamEvent {
    /// <summary>Initializes the event.</summary>
    /// <param name="streams">The streams it came on (<see cref="StreamEvent.Streams"/>).</param>
    public NotificationsMergedEvent(IReadOnlyList<string> streams) : base(streams) { }
}
