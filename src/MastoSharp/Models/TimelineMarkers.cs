namespace Oire.MastoSharp.Models;

/// <summary>
/// The user's read markers, one for each timeline that has one (the documentation's hash of
/// <c>Marker</c> entities, keyed by timeline). Mastodon 3.0
/// (<see cref="Servers.ServerFeature.Markers"/>).
/// </summary>
public sealed record TimelineMarkers {
    /// <summary>
    /// Gets the home timeline's marker, or <see langword="null"/> when it was not asked for or the
    /// user has never saved one.
    /// </summary>
    public Marker? Home { get; init; }

    /// <summary>
    /// Gets the notifications' marker, or <see langword="null"/> when it was not asked for or the
    /// user has never saved one.
    /// </summary>
    public Marker? Notifications { get; init; }
}
