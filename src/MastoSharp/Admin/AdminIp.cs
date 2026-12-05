namespace Oire.MastoSharp.Admin;

/// <summary>An IP address an account's user has signed in from, with when it was last used. Mastodon 3.5.</summary>
public sealed record AdminIp {
    /// <summary>Gets the IP address.</summary>
    public string Ip { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets when the user last used the address.</summary>
    public DateTimeOffset UsedAt { get; init; }
}
