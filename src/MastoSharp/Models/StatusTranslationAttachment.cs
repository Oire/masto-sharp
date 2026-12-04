namespace Oire.MastoSharp.Models;

/// <summary>
/// A media attachment's translated description (<see cref="StatusTranslation.MediaAttachments"/>).
/// Mastodon 4.2.
/// </summary>
public sealed record StatusTranslationAttachment {
    /// <summary>Gets the attachment's ID, as in <see cref="Status.MediaAttachments"/>.</summary>
    public string Id { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the translated description (alt text).</summary>
    public string Description { get; init => field = value ?? string.Empty; } = string.Empty;
}
