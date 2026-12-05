namespace Oire.MastoSharp.Streaming;

/// <summary>
/// The reader fell behind and the connection's buffer (<see cref="StreamingOptions.BufferSize"/>)
/// dropped its oldest events. The client treats it like a reconnect: it fetches what it missed for
/// each view with <see cref="Pagination.FetchNewerAsync"/>. A burst of drops gives one such event,
/// just before the next event that was kept.
/// </summary>
public sealed record EventsDroppedEvent: StreamEvent {
    /// <summary>Initializes the event.</summary>
    /// <param name="count">How many events were dropped.</param>
    public EventsDroppedEvent(int count) : base([]) => Count = count;

    /// <summary>Gets how many events were dropped.</summary>
    public int Count { get; }
}
