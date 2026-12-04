namespace Oire.MastoSharp.Models;

/// <summary>
/// A filter of the older kind (filters v1, <c>/api/v1/filters</c>): one word or phrase, where it
/// applies, and whether the server drops what it matches. Servers without filters v2 have only
/// these (<see cref="Servers.ServerFeature.FiltersV1"/>); on a server with filters v2, each
/// keyword of a v2 filter shows here as a filter of its own.
/// </summary>
/// <remarks>
/// The server only stores a v1 filter, and the client applies it: it hides or collapses the
/// statuses whose text matches <see cref="Phrase"/> in the places <see cref="Context"/> names. The
/// exception is an <see cref="Irreversible"/> filter, which the server applies itself in the home
/// timeline and the notifications.
/// </remarks>
public sealed record LegacyFilter {
    /// <summary>Gets the filter's ID.</summary>
    public string Id { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the word or phrase the filter matches.</summary>
    public string Phrase { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets where the filter applies.</summary>
    public IReadOnlyList<FilterContext> Context { get; init => field = value ?? []; } = [];

    /// <summary>
    /// Gets when the filter stops applying, or <see langword="null"/> when it does not expire.
    /// </summary>
    public DateTimeOffset? ExpiresAt { get; init; }

    /// <summary>
    /// Gets whether the server drops the statuses the filter matches from the home timeline and
    /// the notifications, rather than leaving the client to hide them. Such a status does not come
    /// back when the filter is removed.
    /// </summary>
    public bool Irreversible { get; init; }

    /// <summary>
    /// Gets whether the phrase matches only whole words, rather than also inside longer words.
    /// </summary>
    public bool WholeWord { get; init; }
}
