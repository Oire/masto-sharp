namespace Oire.MastoSharp.Admin;

/// <summary>
/// What to change in an IP block, for <see cref="AdminIpBlocksApi.UpdateAsync"/>. A member left
/// <see langword="null"/> is not sent, and the block keeps what it had.
/// </summary>
public sealed record AdminIpBlockParameters {
    /// <summary>
    /// Gets the range to block (<c>ip</c>), an address with or without its prefix length
    /// (<c>192.0.2.0/24</c>), or <see langword="null"/> (the default) to leave it.
    /// </summary>
    public string? Ip { get; init; }

    /// <summary>
    /// Gets what the block does (<c>severity</c>), or <see langword="null"/> (the default) to leave
    /// it.
    /// </summary>
    public AdminIpBlockSeverity? Severity { get; init; }

    /// <summary>
    /// Gets the moderators' reason for the block (<c>comment</c>), or <see langword="null"/> (the
    /// default) to leave it; an empty string removes it.
    /// </summary>
    public string? Comment { get; init; }

    /// <summary>
    /// Gets how long from now the block lasts (<c>expires_in</c>, sent in whole seconds, a
    /// fraction of a second dropped), or <see langword="null"/> (the default) to leave it. At
    /// least one second.
    /// </summary>
    /// <remarks>
    /// A block that expires cannot be made permanent here: Mastodon does that only for a JSON
    /// <c>null</c>, which the library never sends. Delete the block and create it again without
    /// an expiry instead. A later version may add a way.
    /// </remarks>
    public TimeSpan? ExpiresIn { get; init; }
}
