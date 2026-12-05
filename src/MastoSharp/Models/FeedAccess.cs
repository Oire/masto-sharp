using System.Text.Json.Serialization;
using Oire.MastoSharp.Json;

namespace Oire.MastoSharp.Models;

/// <summary>
/// Who may read a feed (<see cref="InstanceFeedAccess"/>), from the instance document's
/// <c>configuration.timelines_access</c>. Mastodon 4.5. An open set: a value the library does not
/// know is kept as the server sent it, and round-trips.
/// </summary>
/// <param name="Value">
/// The wire value, such as <c>authenticated</c>, or <see langword="null"/> when the server sent
/// none.
/// </param>
[JsonConverter(typeof(OpenEnumConverter<FeedAccess>))]
public readonly record struct FeedAccess(string? Value): IOpenEnum<FeedAccess> {
    /// <summary><c>public</c>: Everyone, signed in or not.</summary>
    public static FeedAccess Public { get; } = new("public");

    /// <summary><c>authenticated</c>: Only signed-in users.</summary>
    public static FeedAccess Authenticated { get; } = new("authenticated");

    /// <summary><c>disabled</c>: Only users whose role lets them view live and topic feeds.</summary>
    public static FeedAccess Disabled { get; } = new("disabled");

    /// <summary>Returns the wire value, or an empty string when there is none.</summary>
    /// <returns>The wire value.</returns>
    public override string ToString() => Value ?? string.Empty;

    static FeedAccess IOpenEnum<FeedAccess>.FromValue(string value) => new(value);
}
