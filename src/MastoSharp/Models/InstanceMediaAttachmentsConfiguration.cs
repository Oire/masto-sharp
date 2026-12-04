namespace Oire.MastoSharp.Models;

/// <summary>A server's limits on media (<see cref="InstanceConfiguration.MediaAttachments"/>).</summary>
public sealed record InstanceMediaAttachmentsConfiguration {
    /// <summary>Gets the MIME types the server accepts for uploads.</summary>
    public IReadOnlyList<string> SupportedMimeTypes { get; init => field = value ?? []; } = [];

    /// <summary>Gets the longest media description allowed, in characters. Mastodon 4.4.</summary>
    public int? DescriptionLimit { get; init; }

    /// <summary>Gets the largest image allowed, in bytes.</summary>
    public long? ImageSizeLimit { get; init; }

    /// <summary>Gets the most pixels (width times height) an image may have.</summary>
    public long? ImageMatrixLimit { get; init; }

    /// <summary>Gets the largest video allowed, in bytes.</summary>
    public long? VideoSizeLimit { get; init; }

    /// <summary>Gets the highest video frame rate allowed.</summary>
    public double? VideoFrameRateLimit { get; init; }

    /// <summary>Gets the most pixels (width times height) a video may have.</summary>
    public long? VideoMatrixLimit { get; init; }
}
