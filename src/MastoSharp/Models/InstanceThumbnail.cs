namespace Oire.MastoSharp.Models;

/// <summary>The image that represents a server (<see cref="Instance.Thumbnail"/>).</summary>
public sealed record InstanceThumbnail {
    /// <summary>Gets the image's address, or an empty string when the server has none.</summary>
    public string Url { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>
    /// Gets the image's description (alt text), or <see langword="null"/> when there is none. Mastodon 4.6.
    /// </summary>
    public string? Description { get; init; }

    /// <summary>Gets a BlurHash of the image, to show while it loads, or <see langword="null"/>.</summary>
    public string? Blurhash { get; init; }

    /// <summary>Gets the image at other resolutions, or <see langword="null"/> when the server sent none.</summary>
    public InstanceThumbnailVersions? Versions { get; init; }
}
