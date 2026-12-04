namespace Oire.MastoSharp.Models;

/// <summary>
/// A filter that matched a status, and what in the status it matched. Mastodon 4.0
/// (<see cref="Servers.ServerFeature.FiltersV2"/>).
/// </summary>
public sealed record FilterResult {
    /// <summary>Gets the filter that matched, without its keywords and statuses.</summary>
    public Filter Filter { get; init => field = value ?? new(); } = new();

    /// <summary>Gets the filter's keywords that the status matched. Empty when none did.</summary>
    public IReadOnlyList<string> KeywordMatches { get; init => field = value ?? []; } = [];

    /// <summary>
    /// Gets the IDs of the filter's statuses that matched: the status's own ID when the filter
    /// names it. Empty when none did.
    /// </summary>
    public IReadOnlyList<string> StatusMatches { get; init => field = value ?? []; } = [];
}
