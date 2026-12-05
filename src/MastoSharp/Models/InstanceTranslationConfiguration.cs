namespace Oire.MastoSharp.Models;

/// <summary>Whether a server translates posts (<see cref="InstanceConfiguration.Translation"/>).</summary>
public sealed record InstanceTranslationConfiguration {
    /// <summary>
    /// Gets whether the server's translation API is available (<see cref="Servers.ServerFeature.Translation"/>).
    /// </summary>
    public bool Enabled { get; init; }
}
