namespace Oire.MastoSharp.Models;

/// <summary>
/// A filter the user set up: the keywords and statuses it matches, where it applies, and what a
/// client does with a match. Mastodon 4.0 (<see cref="Servers.ServerFeature.FiltersV2"/>).
/// </summary>
public sealed record Filter {
    /// <summary>Gets the filter's ID.</summary>
    public string Id { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the name the user gave the filter, which a warning shows.</summary>
    public string Title { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets where the filter applies.</summary>
    public IReadOnlyList<FilterContext> Context { get; init => field = value ?? []; } = [];

    /// <summary>
    /// Gets when the filter stops applying, or <see langword="null"/> when it does not expire.
    /// </summary>
    public DateTimeOffset? ExpiresAt { get; init; }

    /// <summary>Gets what a client does with a status the filter matches.</summary>
    public FilterAction FilterAction { get; init; }

    /// <summary>
    /// Gets the keywords the filter matches. Empty inside a <see cref="FilterResult"/>, where the
    /// server leaves them out.
    /// </summary>
    public IReadOnlyList<FilterKeyword> Keywords { get; init => field = value ?? []; } = [];

    /// <summary>
    /// Gets the statuses the filter matches. Empty inside a <see cref="FilterResult"/>, where the
    /// server leaves them out.
    /// </summary>
    public IReadOnlyList<FilterStatus> Statuses { get; init => field = value ?? []; } = [];
}
