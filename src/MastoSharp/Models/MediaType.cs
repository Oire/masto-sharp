using System.Text.Json.Serialization;
using Oire.MastoSharp.Json;

namespace Oire.MastoSharp.Models;

/// <summary>
/// The kind of a media attachment. An open set: a value the library does not know is kept as
/// the server sent it, and round-trips.
/// </summary>
/// <param name="Value">
/// The wire value, such as <c>image</c>, or <see langword="null"/> when the server sent none.
/// </param>
[JsonConverter(typeof(OpenEnumConverter<MediaType>))]
public readonly record struct MediaType(string? Value): IOpenEnum<MediaType> {
    /// <summary>A file type the server does not support or did not recognize.</summary>
    public static MediaType Unknown { get; } = new("unknown");

    /// <summary>A static image.</summary>
    public static MediaType Image { get; } = new("image");

    /// <summary>A looping animation without sound, such as a converted GIF.</summary>
    public static MediaType Gifv { get; } = new("gifv");

    /// <summary>A video clip.</summary>
    public static MediaType Video { get; } = new("video");

    /// <summary>An audio track.</summary>
    public static MediaType Audio { get; } = new("audio");

    /// <summary>Returns the wire value, or an empty string when there is none.</summary>
    /// <returns>The wire value.</returns>
    public override string ToString() => Value ?? string.Empty;

    static MediaType IOpenEnum<MediaType>.FromValue(string value) => new(value);
}
