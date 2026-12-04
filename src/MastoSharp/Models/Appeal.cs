namespace Oire.MastoSharp.Models;

/// <summary>
/// The user's appeal against a moderation decision, on an <see cref="AccountWarning"/>.
/// Mastodon 4.3.
/// </summary>
public sealed record Appeal {
    /// <summary>Gets the user's text to the moderators.</summary>
    public string Text { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets where the appeal stands.</summary>
    public AppealState State { get; init; }
}
