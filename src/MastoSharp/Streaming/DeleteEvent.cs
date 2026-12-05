namespace Oire.MastoSharp.Streaming;

/// <summary>A status was deleted (the <c>delete</c> event), to remove it where it is shown.</summary>
public sealed record DeleteEvent: StreamEvent {
    /// <summary>Initializes the event.</summary>
    /// <param name="statusId">The deleted status's ID.</param>
    /// <param name="streams">The streams it came on (<see cref="StreamEvent.Streams"/>).</param>
    /// <exception cref="ArgumentNullException"><paramref name="statusId"/> is <see langword="null"/>.</exception>
    public DeleteEvent(string statusId, IReadOnlyList<string> streams) : base(streams) {
        ArgumentNullException.ThrowIfNull(statusId);
        StatusId = statusId;
    }

    /// <summary>Gets the deleted status's ID.</summary>
    public string StatusId { get; }
}
