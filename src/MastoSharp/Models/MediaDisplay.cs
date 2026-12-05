using System.Text.Json.Serialization;
using Oire.MastoSharp.Json;

namespace Oire.MastoSharp.Models;

/// <summary>
/// How the user wants media shown (<see cref="UserPreferences.ExpandMedia"/>). An open set: a
/// value the library does not know is kept as the server sent it, and round-trips.
/// </summary>
/// <param name="Value">
/// The wire value, such as <c>default</c>, or <see langword="null"/> when the server sent none.
/// </param>
[JsonConverter(typeof(OpenEnumConverter<MediaDisplay>))]
public readonly record struct MediaDisplay(string? Value): IOpenEnum<MediaDisplay> {
    /// <summary>Hide media marked sensitive, and show the rest.</summary>
    public static MediaDisplay Default { get; } = new("default");

    /// <summary>Show all media, even media marked sensitive.</summary>
    public static MediaDisplay ShowAll { get; } = new("show_all");

    /// <summary>Hide all media, even media not marked sensitive.</summary>
    public static MediaDisplay HideAll { get; } = new("hide_all");

    /// <summary>Returns the wire value, or an empty string when there is none.</summary>
    /// <returns>The wire value.</returns>
    public override string ToString() => Value ?? string.Empty;

    static MediaDisplay IOpenEnum<MediaDisplay>.FromValue(string value) => new(value);
}
