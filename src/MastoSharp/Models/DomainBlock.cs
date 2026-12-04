namespace Oire.MastoSharp.Models;

/// <summary>
/// A server another server blocks, as it publishes its moderated servers (<see
/// cref="Api.InstanceApi.GetDomainBlocksAsync"/>). Mastodon 4.0.
/// </summary>
public sealed record DomainBlock {
    /// <summary>Gets the blocked domain, which may be partly hidden (<c>exa***.com</c>).</summary>
    public string Domain { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the SHA-256 digest of the domain, to match a hidden one.</summary>
    public string Digest { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets how strongly the domain is blocked.</summary>
    public DomainBlockSeverity Severity { get; init; }

    /// <summary>Gets the reason the server gives, or <see langword="null"/>.</summary>
    public string? Comment { get; init; }
}
