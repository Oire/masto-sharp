namespace Oire.MastoSharp.Models;

/// <summary>An account an <see cref="Announcement"/> mentions.</summary>
public sealed record AnnouncementAccount {
    /// <summary>Gets the mentioned account's ID.</summary>
    public string Id { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the mentioned account's username, without the domain.</summary>
    public string Username { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the address of the mentioned account's profile.</summary>
    public string Url { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>
    /// Gets the mentioned account's handle as this server writes it: the username for a local
    /// account, <c>username@domain</c> for a remote one.
    /// </summary>
    public string Acct { get; init => field = value ?? string.Empty; } = string.Empty;
}
