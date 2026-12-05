namespace Oire.MastoSharp.Models;

/// <summary>The figures in the older instance document (<see cref="LegacyInstance.Stats"/>).</summary>
public sealed record LegacyInstanceStats {
    /// <summary>Gets how many users the server has.</summary>
    public long UserCount { get; init; }

    /// <summary>Gets how many posts the server has.</summary>
    public long StatusCount { get; init; }

    /// <summary>Gets how many other servers the server knows.</summary>
    public long DomainCount { get; init; }
}
