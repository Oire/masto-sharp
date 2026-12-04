using Oire.MastoSharp.Models;

namespace Oire.MastoSharp.Api;

/// <summary>
/// A change to a media attachment already attached to a status, made through the status's edit
/// (<see cref="EditStatusParameters.MediaAttributes"/>), since Mastodon changes attached media
/// only there. A member left <see langword="null"/> leaves that attribute as it is.
/// </summary>
public sealed record MediaAttributeParameters {
    /// <summary>
    /// Gets the attachment's ID (<c>id</c>), which must also be in
    /// <see cref="EditStatusParameters.MediaIds"/>.
    /// </summary>
    public required string Id { get; init; }

    /// <summary>
    /// Gets the new description (alt text, <c>description</c>), or <see langword="null"/> (the
    /// default) to leave it as it is. An empty one clears it, which
    /// <see cref="MastodonClientOptions.RequireMediaDescriptions"/> refuses.
    /// </summary>
    public string? Description { get; init; }

    /// <summary>
    /// Gets the new focal point (<c>focus</c>), each coordinate from -1.0 to 1.0, or
    /// <see langword="null"/> (the default) to leave it as it is.
    /// </summary>
    public MediaFocus? Focus { get; init; }
}
