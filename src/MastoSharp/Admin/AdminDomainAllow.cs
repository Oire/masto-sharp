namespace Oire.MastoSharp.Admin;

/// <summary>
/// A domain the server federates with when it federates only with the domains it allows
/// (<see cref="AdminDomainAllowsApi"/>). Mastodon 4.0.
/// </summary>
public sealed record AdminDomainAllow {
    /// <summary>Gets the allow's ID on the server.</summary>
    public string Id { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the allowed domain.</summary>
    public string Domain { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets when the domain was allowed.</summary>
    public DateTimeOffset CreatedAt { get; init; }
}
