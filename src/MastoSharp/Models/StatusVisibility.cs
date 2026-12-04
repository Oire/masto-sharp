using System.Text.Json.Serialization;
using Oire.MastoSharp.Json;

namespace Oire.MastoSharp.Models;

/// <summary>
/// Who can see a status. An open set: a value the library does not know, such as Pleroma's
/// <c>list</c>, is kept as the server sent it, and round-trips.
/// </summary>
/// <param name="Value">
/// The wire value, such as <c>public</c>, or <see langword="null"/> when the server sent none.
/// </param>
[JsonConverter(typeof(OpenEnumConverter<StatusVisibility>))]
public readonly record struct StatusVisibility(string? Value): IOpenEnum<StatusVisibility> {
    /// <summary>Visible to everyone, and shown in public timelines.</summary>
    public static StatusVisibility Public { get; } = new("public");

    /// <summary>
    /// Visible to everyone, but left out of public timelines (quiet public in Mastodon's
    /// interface).
    /// </summary>
    public static StatusVisibility Unlisted { get; } = new("unlisted");

    /// <summary>Visible to the author's followers and to the accounts it mentions.</summary>
    public static StatusVisibility Private { get; } = new("private");

    /// <summary>Visible only to the accounts it mentions.</summary>
    public static StatusVisibility Direct { get; } = new("direct");

    /// <summary>
    /// Visible to everyone, but only on the author's server, and never sent to other servers
    /// (<c>local</c>): Akkoma's and Pleroma's local-only posts, not Mastodon's
    /// (<see cref="Servers.ServerFeature.LocalOnlyPosts"/>). glitch-soc, Hometown and GoToSocial
    /// keep a post on its server with <see cref="Api.PostStatusParameters.LocalOnly"/> instead;
    /// <see cref="Status.LocalOnly"/> reads both.
    /// </summary>
    public static StatusVisibility Local { get; } = new("local");

    /// <summary>Returns the wire value, or an empty string when there is none.</summary>
    /// <returns>The wire value.</returns>
    public override string ToString() => Value ?? string.Empty;

    static StatusVisibility IOpenEnum<StatusVisibility>.FromValue(string value) => new(value);
}
