using System.Text.Json.Serialization;
using Oire.MastoSharp.Json;

namespace Oire.MastoSharp.Models;

/// <summary>
/// What a client does with a status a filter matches. An open set: a value the library does not
/// know is kept as the server sent it, and round-trips; Mastodon's documentation asks that it be
/// treated as <see cref="Warn"/>.
/// </summary>
/// <param name="Value">
/// The wire value, such as <c>warn</c>, or <see langword="null"/> when the server sent none.
/// </param>
[JsonConverter(typeof(OpenEnumConverter<FilterAction>))]
public readonly record struct FilterAction(string? Value): IOpenEnum<FilterAction> {
    /// <summary>
    /// Show a warning naming the filter by its title, behind which the user can open the status.
    /// The default.
    /// </summary>
    public static FilterAction Warn { get; } = new("warn");

    /// <summary>Do not show the status at all.</summary>
    public static FilterAction Hide { get; } = new("hide");

    /// <summary>
    /// Hide the status's media behind a warning naming the filter. Mastodon 4.4
    /// (<see cref="Servers.ServerFeature.FilterBlur"/>).
    /// </summary>
    public static FilterAction Blur { get; } = new("blur");

    /// <summary>Returns the wire value, or an empty string when there is none.</summary>
    /// <returns>The wire value.</returns>
    public override string ToString() => Value ?? string.Empty;

    static FilterAction IOpenEnum<FilterAction>.FromValue(string value) => new(value);
}
