using Oire.MastoSharp.Models;

namespace Oire.MastoSharp.Admin;

/// <summary>
/// How a domain block works, for <see cref="AdminDomainBlocksApi.CreateAsync"/> and
/// <see cref="AdminDomainBlocksApi.UpdateAsync"/>. A member left <see langword="null"/> is not
/// sent: a new block then takes the server's default, and a changed one keeps what it had.
/// </summary>
public sealed record AdminDomainBlockParameters {
    /// <summary>
    /// Gets what the block does (<c>severity</c>): <see cref="DomainBlockSeverity.Silence"/> (the
    /// server's default for a new block), <see cref="DomainBlockSeverity.Suspend"/> or
    /// <see cref="DomainBlockSeverity.Noop"/>; or <see langword="null"/> (the default) to leave it.
    /// </summary>
    public DomainBlockSeverity? Severity { get; init; }

    /// <summary>
    /// Gets whether to refuse the domain's media (<c>reject_media</c>), or <see langword="null"/>
    /// (the default) to leave it; a new block does not by default.
    /// </summary>
    public bool? RejectMedia { get; init; }

    /// <summary>
    /// Gets whether to refuse the domain's reports (<c>reject_reports</c>), or
    /// <see langword="null"/> (the default) to leave it; a new block does not by default.
    /// </summary>
    public bool? RejectReports { get; init; }

    /// <summary>
    /// Gets the moderators' own note on the block (<c>private_comment</c>), or
    /// <see langword="null"/> (the default) to leave it; an empty string removes it.
    /// </summary>
    public string? PrivateComment { get; init; }

    /// <summary>
    /// Gets the reason to give the public (<c>public_comment</c>), or <see langword="null"/> (the
    /// default) to leave it; an empty string removes it.
    /// </summary>
    public string? PublicComment { get; init; }

    /// <summary>
    /// Gets whether to hide part of the domain where the list is public (<c>obfuscate</c>), or
    /// <see langword="null"/> (the default) to leave it; a new block does not by default.
    /// </summary>
    public bool? Obfuscate { get; init; }

    internal AdminDomainBlockBody ToBody(string? domain) => new() {
        Domain = domain,
        Severity = Severity is { Value: not null } ? Severity : null,
        RejectMedia = RejectMedia,
        RejectReports = RejectReports,
        PrivateComment = PrivateComment,
        PublicComment = PublicComment,
        Obfuscate = Obfuscate,
    };
}
