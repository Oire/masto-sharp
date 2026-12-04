namespace Oire.MastoSharp.Models;

/// <summary>
/// A read marker: the last item of one timeline the user has read, which the server keeps so that
/// each of the user's clients can pick up where the user left off. Mastodon 3.0
/// (<see cref="Servers.ServerFeature.Markers"/>).
/// </summary>
public sealed record Marker {
    /// <summary>
    /// Gets the ID of the last item read: a status's ID in the home timeline, a notification's in
    /// the notifications.
    /// </summary>
    public string LastReadId { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>
    /// Gets the marker's version, which the server raises with each save, so a client can tell
    /// whether another client has moved the marker since it last read it.
    /// </summary>
    public int Version { get; init; }

    /// <summary>Gets when the marker was last saved.</summary>
    public DateTimeOffset UpdatedAt { get; init; }
}
