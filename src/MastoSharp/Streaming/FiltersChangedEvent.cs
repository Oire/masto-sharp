namespace Oire.MastoSharp.Streaming;

/// <summary>
/// The user's filters changed (the <c>filters_changed</c> event), in this client or another: the
/// cue to fetch them again (<see cref="Api.FiltersApi.GetAllAsync"/>, or
/// <see cref="Api.LegacyFiltersApi.GetAllAsync"/> on a server without filters v2), and to reload
/// the timelines they apply to.
/// </summary>
public sealed record FiltersChangedEvent: StreamEvent {
    /// <summary>Initializes the event.</summary>
    /// <param name="streams">The streams it came on (<see cref="StreamEvent.Streams"/>).</param>
    public FiltersChangedEvent(IReadOnlyList<string> streams) : base(streams) { }
}
