namespace Oire.MastoSharp.Models;

/// <summary>A status an <see cref="Announcement"/> links to.</summary>
public sealed record AnnouncementStatus {
    /// <summary>Gets the linked status's ID.</summary>
    public string Id { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the linked status's address.</summary>
    public string Url { get; init => field = value ?? string.Empty; } = string.Empty;
}
