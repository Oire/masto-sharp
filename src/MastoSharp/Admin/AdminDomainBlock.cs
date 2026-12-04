using Oire.MastoSharp.Models;

namespace Oire.MastoSharp.Admin;

/// <summary>
/// A domain the server limits or refuses to federate with, as its moderators see it
/// (<see cref="AdminDomainBlocksApi"/>). Mastodon 4.0. Everyone can read the public part of the
/// list through <see cref="Api.InstanceApi"/>.
/// </summary>
public sealed record AdminDomainBlock {
    /// <summary>Gets the block's ID on the server.</summary>
    public string Id { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the blocked domain, its subdomains included.</summary>
    public string Domain { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>
    /// Gets the SHA-256 digest of the domain, in hexadecimal, or <see langword="null"/> before
    /// Mastodon 4.3.
    /// </summary>
    public string? Digest { get; init; }

    /// <summary>Gets when the domain was blocked.</summary>
    public DateTimeOffset CreatedAt { get; init; }

    /// <summary>
    /// Gets what the block does: <see cref="DomainBlockSeverity.Silence"/>,
    /// <see cref="DomainBlockSeverity.Suspend"/> or <see cref="DomainBlockSeverity.Noop"/>.
    /// </summary>
    public DomainBlockSeverity Severity { get; init; }

    /// <summary>Gets whether the server refuses the domain's media.</summary>
    public bool RejectMedia { get; init; }

    /// <summary>Gets whether the server refuses the domain's reports.</summary>
    public bool RejectReports { get; init; }

    /// <summary>
    /// Gets the moderators' own note on the block, or <see langword="null"/> when there is none.
    /// </summary>
    public string? PrivateComment { get; init; }

    /// <summary>
    /// Gets the reason the server gives the public, or <see langword="null"/> when there is none.
    /// </summary>
    public string? PublicComment { get; init; }

    /// <summary>Gets whether the domain is partly hidden where the list is public.</summary>
    public bool Obfuscate { get; init; }
}
