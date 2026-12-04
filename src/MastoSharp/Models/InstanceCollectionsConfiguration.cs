namespace Oire.MastoSharp.Models;

/// <summary>A server's limits on collections (<see cref="InstanceConfiguration.Collections"/>). Mastodon 5.0.</summary>
public sealed record InstanceCollectionsConfiguration {
    /// <summary>Gets the most accounts a collection may hold.</summary>
    public int? MaxItems { get; init; }

    /// <summary>Gets the longest name a collection may have.</summary>
    public int? MaxNameLength { get; init; }

    /// <summary>Gets the longest description a collection may have.</summary>
    public int? MaxDescriptionLength { get; init; }
}
