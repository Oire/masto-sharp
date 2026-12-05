namespace Oire.MastoSharp.Models;

/// <summary>
/// A status a filter matches by its ID. Mastodon 4.0 (<see cref="Servers.ServerFeature.FiltersV2"/>).
/// </summary>
public sealed record FilterStatus {
    /// <summary>Gets the entry's ID in the filter.</summary>
    public string Id { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the ID of the filtered status.</summary>
    public string StatusId { get; init => field = value ?? string.Empty; } = string.Empty;
}
