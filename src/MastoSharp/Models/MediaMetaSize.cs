namespace Oire.MastoSharp.Models;

/// <summary>
/// The dimensions and timing of one version of a media attachment (the original or the small
/// preview). Each value is <see langword="null"/> when the server did not send it, which depends
/// on the kind of media.
/// </summary>
public sealed record MediaMetaSize {
    /// <summary>Gets the width, in pixels.</summary>
    public int? Width { get; init; }

    /// <summary>Gets the height, in pixels.</summary>
    public int? Height { get; init; }

    /// <summary>Gets the dimensions as text, such as <c>640x480</c>.</summary>
    public string? Size { get; init; }

    /// <summary>Gets the aspect ratio, the width divided by the height.</summary>
    public double? Aspect { get; init; }

    /// <summary>Gets a video's frame rate, as a fraction such as <c>30000/1001</c>.</summary>
    public string? FrameRate { get; init; }

    /// <summary>Gets a video's or an audio track's length, in seconds.</summary>
    public double? Duration { get; init; }

    /// <summary>Gets a video's or an audio track's bit rate, in bits per second.</summary>
    public long? Bitrate { get; init; }
}
