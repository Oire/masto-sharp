using Oire.MastoSharp.Models;

namespace Oire.MastoSharp.Streaming;

/// <summary>A new status in a stream (the <c>update</c> event).</summary>
public sealed record StatusEvent: StreamEvent {
    /// <summary>Initializes the event.</summary>
    /// <param name="status">The new status.</param>
    /// <param name="streams">The streams it came on (<see cref="StreamEvent.Streams"/>).</param>
    /// <exception cref="ArgumentNullException"><paramref name="status"/> is <see langword="null"/>.</exception>
    public StatusEvent(Status status, IReadOnlyList<string> streams) : base(streams) {
        ArgumentNullException.ThrowIfNull(status);
        Status = status;
    }

    /// <summary>Gets the new status.</summary>
    public Status Status { get; }
}
