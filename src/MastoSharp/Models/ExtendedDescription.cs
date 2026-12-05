namespace Oire.MastoSharp.Models;

/// <summary>
/// A server's extended description, its about page (<see cref="Api.InstanceApi.GetExtendedDescriptionAsync"/>).
/// Mastodon 4.0.
/// </summary>
public sealed record ExtendedDescription {
    /// <summary>Gets when the description last changed.</summary>
    public DateTimeOffset UpdatedAt { get; init; }

    /// <summary>Gets the description (HTML, untrusted).</summary>
    public string Content { get; init => field = value ?? string.Empty; } = string.Empty;
}
