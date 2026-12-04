namespace Oire.MastoSharp.Models;

/// <summary>A server's figures about its users (<see cref="InstanceUsage.Users"/>).</summary>
public sealed record InstanceUsageUsers {
    /// <summary>Gets how many users were active in the past four weeks; 0 on a server that limits federation.</summary>
    public long ActiveMonth { get; init; }
}
