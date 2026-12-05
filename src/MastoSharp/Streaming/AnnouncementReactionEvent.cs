namespace Oire.MastoSharp.Streaming;

/// <summary>
/// The count of one emoji reaction to an announcement changed (the <c>announcement.reaction</c>
/// event, on the user stream), to update the reaction shown. Mastodon 3.1
/// (<see cref="Servers.ServerFeature.Announcements"/>).
/// </summary>
/// <remarks>
/// The event says nothing about who reacted, so it does not change whether the user reacted
/// (<see cref="Models.AnnouncementReaction.Me"/>). A count of 0 means the last reaction with that
/// emoji was removed.
/// </remarks>
public sealed record AnnouncementReactionEvent: StreamEvent {
    /// <summary>Initializes the event.</summary>
    /// <param name="announcementId">The ID of the announcement reacted to.</param>
    /// <param name="name">The emoji: a Unicode emoji, or a custom emoji's shortcode.</param>
    /// <param name="count">How many users now react with the emoji.</param>
    /// <param name="streams">The streams it came on (<see cref="StreamEvent.Streams"/>).</param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="announcementId"/> or <paramref name="name"/> is <see langword="null"/>.
    /// </exception>
    public AnnouncementReactionEvent(string announcementId, string name, int count, IReadOnlyList<string> streams)
        : base(streams) {
        ArgumentNullException.ThrowIfNull(announcementId);
        ArgumentNullException.ThrowIfNull(name);
        AnnouncementId = announcementId;
        Name = name;
        Count = count;
    }

    /// <summary>Gets the ID of the announcement reacted to.</summary>
    public string AnnouncementId { get; }

    /// <summary>Gets the emoji: a Unicode emoji, or a custom emoji's shortcode (without colons).</summary>
    public string Name { get; }

    /// <summary>Gets how many users now react with the emoji.</summary>
    public int Count { get; }
}
