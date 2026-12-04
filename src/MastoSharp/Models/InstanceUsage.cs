namespace Oire.MastoSharp.Models;

/// <summary>A server's usage figures (<see cref="Instance.Usage"/>).</summary>
public sealed record InstanceUsage {
    /// <summary>Gets the figures about users.</summary>
    public InstanceUsageUsers Users { get; init => field = value ?? new(); } = new();
}
