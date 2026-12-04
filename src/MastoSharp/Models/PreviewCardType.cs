using System.Text.Json.Serialization;
using Oire.MastoSharp.Json;

namespace Oire.MastoSharp.Models;

/// <summary>
/// The kind of a link's preview card, after oEmbed's types. An open set: a value the library
/// does not know is kept as the server sent it, and round-trips.
/// </summary>
/// <param name="Value">
/// The wire value, such as <c>link</c>, or <see langword="null"/> when the server sent none.
/// </param>
[JsonConverter(typeof(OpenEnumConverter<PreviewCardType>))]
public readonly record struct PreviewCardType(string? Value): IOpenEnum<PreviewCardType> {
    /// <summary>A link to a page.</summary>
    public static PreviewCardType Link { get; } = new("link");

    /// <summary>A photo.</summary>
    public static PreviewCardType Photo { get; } = new("photo");

    /// <summary>A video, which <see cref="PreviewCard.Html"/> may embed.</summary>
    public static PreviewCardType Video { get; } = new("video");

    /// <summary>An embedded frame. Mastodon does not accept these, so they are not seen in practice.</summary>
    public static PreviewCardType Rich { get; } = new("rich");

    /// <summary>Returns the wire value, or an empty string when there is none.</summary>
    /// <returns>The wire value.</returns>
    public override string ToString() => Value ?? string.Empty;

    static PreviewCardType IOpenEnum<PreviewCardType>.FromValue(string value) => new(value);
}
