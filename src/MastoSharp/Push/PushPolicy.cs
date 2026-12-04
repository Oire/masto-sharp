using System.Text.Json.Serialization;
using Oire.MastoSharp.Json;

namespace Oire.MastoSharp.Push;

/// <summary>
/// Whose notifications a Web Push subscription delivers (<c>data[policy]</c>). Mastodon 3.4. An
/// open set: a value the library does not know is kept as the server sent it, and round-trips.
/// </summary>
/// <param name="Value">
/// The wire value, such as <c>all</c>, or <see langword="null"/> when the server sent none (before
/// Mastodon 3.4, which delivers every notification).
/// </param>
[JsonConverter(typeof(OpenEnumConverter<PushPolicy>))]
public readonly record struct PushPolicy(string? Value): IOpenEnum<PushPolicy> {
    /// <summary>Notifications from every account (<c>all</c>), the server's default.</summary>
    public static PushPolicy All { get; } = new("all");

    /// <summary>Only notifications from accounts the user follows (<c>followed</c>).</summary>
    public static PushPolicy Followed { get; } = new("followed");

    /// <summary>Only notifications from accounts that follow the user (<c>follower</c>).</summary>
    public static PushPolicy Follower { get; } = new("follower");

    /// <summary>No notifications at all (<c>none</c>): the subscription stays, and pushes nothing.</summary>
    public static PushPolicy None { get; } = new("none");

    /// <summary>Returns the wire value, or an empty string when there is none.</summary>
    /// <returns>The wire value.</returns>
    public override string ToString() => Value ?? string.Empty;

    static PushPolicy IOpenEnum<PushPolicy>.FromValue(string value) => new(value);
}
