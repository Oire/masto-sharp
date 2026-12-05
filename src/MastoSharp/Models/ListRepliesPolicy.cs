using System.Text.Json.Serialization;
using Oire.MastoSharp.Json;

namespace Oire.MastoSharp.Models;

/// <summary>
/// Which replies a list's timeline shows (<c>replies_policy</c>). Mastodon 3.3. An open set: a
/// value the library does not know is kept as the server sent it, and round-trips.
/// </summary>
/// <param name="Value">
/// The wire value, such as <c>list</c>, or <see langword="null"/> when the server sent none.
/// </param>
[JsonConverter(typeof(OpenEnumConverter<ListRepliesPolicy>))]
public readonly record struct ListRepliesPolicy(string? Value): IOpenEnum<ListRepliesPolicy> {
    /// <summary>Replies to any account the user follows.</summary>
    public static ListRepliesPolicy Followed { get; } = new("followed");

    /// <summary>Replies to the list's members only.</summary>
    public static ListRepliesPolicy List { get; } = new("list");

    /// <summary>No replies at all.</summary>
    public static ListRepliesPolicy None { get; } = new("none");

    /// <summary>Returns the wire value, or an empty string when there is none.</summary>
    /// <returns>The wire value.</returns>
    public override string ToString() => Value ?? string.Empty;

    static ListRepliesPolicy IOpenEnum<ListRepliesPolicy>.FromValue(string value) => new(value);
}
