namespace Oire.MastoSharp.Models;

/// <summary>An image, video, animation or audio track attached to a status.</summary>
public sealed record MediaAttachment {
    /// <summary>Gets the attachment's ID.</summary>
    public string Id { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>Gets the kind of media.</summary>
    public MediaType Type { get; init; }

    /// <summary>
    /// Gets the address of the full-size file, or <see langword="null"/> while the server is
    /// still processing an upload.
    /// </summary>
    public string? Url { get; init; }

    /// <summary>
    /// Gets the address of a scaled-down preview, or <see langword="null"/> when there is none.
    /// </summary>
    public string? PreviewUrl { get; init; }

    /// <summary>
    /// Gets the address of the original file on its own server, or <see langword="null"/> for a
    /// local attachment.
    /// </summary>
    public string? RemoteUrl { get; init; }

    /// <summary>
    /// Gets what the server measured of the file (dimensions, length, focal point), or
    /// <see langword="null"/> when it sent nothing.
    /// </summary>
    public MediaMeta? Meta { get; init; }

    /// <summary>
    /// Gets the attachment's description (its alt text), for people who cannot see or hear it and
    /// for when it does not load, or <see langword="null"/> when the author gave none.
    /// </summary>
    public string? Description { get; init; }

    /// <summary>
    /// Gets a BlurHash of the image, from which a client can draw a blurred placeholder before it
    /// is downloaded, or <see langword="null"/> when there is none.
    /// </summary>
    public string? Blurhash { get; init; }
}
