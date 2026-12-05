using Oire.MastoSharp.Models;

namespace Oire.MastoSharp.Streaming;

/// <summary>
/// An edited status in a stream (the <c>status.update</c> event), to replace the one shown.
/// Mastodon 3.5 (<see cref="Servers.ServerFeature.Edit"/>).
/// </summary>
public sealed record StatusEditEvent: StreamEvent {
    /// <summary>Initializes the event.</summary>
    /// <param name="status">The status as edited.</param>
    /// <param name="streams">The streams it came on (<see cref="StreamEvent.Streams"/>).</param>
    /// <exception cref="ArgumentNullException"><paramref name="status"/> is <see langword="null"/>.</exception>
    public StatusEditEvent(Status status, IReadOnlyList<string> streams) : base(streams) {
        ArgumentNullException.ThrowIfNull(status);
        Status = status;
    }

    /// <summary>Gets the status as edited.</summary>
    public Status Status { get; }
}
