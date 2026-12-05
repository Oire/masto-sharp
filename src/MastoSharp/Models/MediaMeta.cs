namespace Oire.MastoSharp.Models;

/// <summary>
/// What the server measured of a media attachment. Each value is <see langword="null"/> when the
/// server did not send it, which depends on the kind of media and on the server.
/// </summary>
public sealed record MediaMeta {
    /// <summary>Gets the measures of the original file.</summary>
    public MediaMetaSize? Original { get; init; }

    /// <summary>Gets the measures of the small preview.</summary>
    public MediaMetaSize? Small { get; init; }

    /// <summary>Gets an image's focal point, for cropping thumbnails.</summary>
    public MediaFocus? Focus { get; init; }

    /// <summary>Gets a video's or an audio track's length as text, such as <c>0:01:28.65</c>.</summary>
    public string? Length { get; init; }

    /// <summary>Gets a video's or an audio track's length, in seconds.</summary>
    public double? Duration { get; init; }

    /// <summary>Gets a video's frames per second.</summary>
    public double? Fps { get; init; }

    /// <summary>Gets the dimensions as text, such as <c>1280x720</c>.</summary>
    public string? Size { get; init; }

    /// <summary>Gets the width, in pixels.</summary>
    public int? Width { get; init; }

    /// <summary>Gets the height, in pixels.</summary>
    public int? Height { get; init; }

    /// <summary>Gets the aspect ratio, the width divided by the height.</summary>
    public double? Aspect { get; init; }

    /// <summary>Gets the audio codec, such as <c>aac</c> or <c>mp3</c>.</summary>
    public string? AudioEncode { get; init; }

    /// <summary>Gets the audio's sample rate as text, such as <c>44100 Hz</c>.</summary>
    public string? AudioBitrate { get; init; }

    /// <summary>Gets the audio's channels as text, such as <c>stereo</c>.</summary>
    public string? AudioChannels { get; init; }
}
