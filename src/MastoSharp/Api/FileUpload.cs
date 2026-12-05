namespace Oire.MastoSharp.Api;

/// <summary>
/// A file to upload with a request: a media attachment's thumbnail
/// (<see cref="MediaUpload.Thumbnail"/>), and an avatar or a header image.
/// </summary>
/// <remarks>
/// The stream stays the caller's: the library reads it from its current position to its end and
/// never disposes it, so the caller disposes it after the call.
/// </remarks>
public sealed record FileUpload {
    /// <summary>Gets the file's content, read from its current position to its end.</summary>
    public required Stream Content { get; init; }

    /// <summary>Gets the file's name, such as <c>cover.jpg</c>, which the server may keep.</summary>
    public required string FileName { get; init; }

    /// <summary>Gets the file's media type, such as <c>image/jpeg</c>.</summary>
    public required string ContentType { get; init; }
}
