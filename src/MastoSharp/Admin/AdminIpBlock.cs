namespace Oire.MastoSharp.Admin;

/// <summary>
/// A range of IP addresses whose sign-ups, or all access, the server limits
/// (<see cref="AdminIpBlocksApi"/>). Mastodon 4.0.
/// </summary>
public sealed record AdminIpBlock {
    /// <summary>Gets the block's ID on the server.</summary>
    public string Id { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the blocked range, an address and its prefix length (<c>192.0.2.0/24</c>).</summary>
    public string Ip { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets what the block does.</summary>
    public AdminIpBlockSeverity Severity { get; init; }

    /// <summary>Gets the moderators' reason for the block; empty when there is none.</summary>
    public string Comment { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets when the range was blocked.</summary>
    public DateTimeOffset CreatedAt { get; init; }

    /// <summary>
    /// Gets when the block ends, or <see langword="null"/> for a block that does not end.
    /// </summary>
    public DateTimeOffset? ExpiresAt { get; init; }
}
