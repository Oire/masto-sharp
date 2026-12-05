using System.Text.Json.Serialization;
using Oire.MastoSharp.Json;

namespace Oire.MastoSharp.Models;

/// <summary>
/// Where a filter applies. An open set: a value the library does not know is kept as the server
/// sent it, and round-trips.
/// </summary>
/// <param name="Value">
/// The wire value, such as <c>home</c>, or <see langword="null"/> when the server sent none.
/// </param>
[JsonConverter(typeof(OpenEnumConverter<FilterContext>))]
public readonly record struct FilterContext(string? Value): IOpenEnum<FilterContext> {
    /// <summary>The home timeline and lists.</summary>
    public static FilterContext Home { get; } = new("home");

    /// <summary>The notifications.</summary>
    public static FilterContext Notifications { get; } = new("notifications");

    /// <summary>The public timelines.</summary>
    public static FilterContext Public { get; } = new("public");

    /// <summary>A thread, opened from one of its statuses.</summary>
    public static FilterContext Thread { get; } = new("thread");

    /// <summary>An account's profile.</summary>
    public static FilterContext Account { get; } = new("account");

    /// <summary>Returns the wire value, or an empty string when there is none.</summary>
    /// <returns>The wire value.</returns>
    public override string ToString() => Value ?? string.Empty;

    static FilterContext IOpenEnum<FilterContext>.FromValue(string value) => new(value);
}
