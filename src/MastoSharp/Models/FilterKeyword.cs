namespace Oire.MastoSharp.Models;

/// <summary>A word or phrase a filter matches. Mastodon 4.0 (<see cref="Servers.ServerFeature.FiltersV2"/>).</summary>
public sealed record FilterKeyword {
    /// <summary>Gets the keyword's ID.</summary>
    public string Id { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the word or phrase.</summary>
    public string Keyword { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>
    /// Gets whether the keyword matches only whole words, rather than also inside longer words.
    /// </summary>
    public bool WholeWord { get; init; }
}
