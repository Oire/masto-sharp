using Oire.MastoSharp.Models;

namespace Oire.MastoSharp.Api;

/// <summary>
/// A media file to upload with <see cref="MediaApi.UploadAsync"/>: an image, a video, an animation
/// or an audio track, with its description and, for an image, its focal point.
/// </summary>
/// <remarks>
/// The stream stays the caller's: the library reads it from its current position to its end and
/// never disposes it, so the caller disposes it after the call. The instance document's
/// <see cref="InstanceMediaAttachmentsConfiguration"/> gives the media types and sizes a server
/// takes, and how long a description may be.
/// </remarks>
public sealed record MediaUpload {
    /// <summary>Gets the file's content (<c>file</c>), read from its current position to its end.</summary>
    public required Stream Content { get; init; }

    /// <summary>Gets the file's name, such as <c>harbor.jpg</c>, which the server may keep.</summary>
    public required string FileName { get; init; }

    /// <summary>Gets the file's media type, such as <c>image/jpeg</c> or <c>video/mp4</c>.</summary>
    public required string ContentType { get; init; }

    /// <summary>
    /// Gets the description (<c>description</c>, the alt text) for people who cannot see or hear
    /// the media, or <see langword="null"/> (the default) for none. With
    /// <see cref="MastodonClientOptions.RequireMediaDescriptions"/> on, an upload without one is
    /// refused before it is sent.
    /// </summary>
    public string? Description { get; init; }

    /// <summary>
    /// Gets an image's focal point (<c>focus</c>, sent as <c>x,y</c>), each coordinate from -1.0 to
    /// 1.0, or <see langword="null"/> (the default) for the center.
    /// </summary>
    public MediaFocus? Focus { get; init; }

    /// <summary>
    /// Gets a custom preview for a video or an audio track (<c>thumbnail</c>), or
    /// <see langword="null"/> (the default) for the server's own. Its stream stays the caller's
    /// too.
    /// </summary>
    public FileUpload? Thumbnail { get; init; }
}
