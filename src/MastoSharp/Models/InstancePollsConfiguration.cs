namespace Oire.MastoSharp.Models;

/// <summary>A server's limits on polls (<see cref="InstanceConfiguration.Polls"/>).</summary>
public sealed record InstancePollsConfiguration {
    /// <summary>Gets the most options a poll may have.</summary>
    public int? MaxOptions { get; init; }

    /// <summary>Gets the most characters an option may have.</summary>
    public int? MaxCharactersPerOption { get; init; }

    /// <summary>Gets the shortest a poll may run, in seconds.</summary>
    public int? MinExpiration { get; init; }

    /// <summary>Gets the longest a poll may run, in seconds.</summary>
    public int? MaxExpiration { get; init; }
}
