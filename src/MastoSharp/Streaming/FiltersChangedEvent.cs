namespace Oire.MastoSharp.Streaming;

/// <summary>
/// The user's filters changed (the <c>filters_changed</c> event): the client fetches them again, and
/// the timelines they apply to.
/// </summary>
public sealed record FiltersChangedEvent: StreamEvent {
    /// <summary>Initializes the event.</summary>
    /// <param name="streams">The streams it came on (<see cref="StreamEvent.Streams"/>).</param>
    public FiltersChangedEvent(IReadOnlyList<string> streams) : base(streams) { }
}
