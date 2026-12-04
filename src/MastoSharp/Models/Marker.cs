using System.Text.Json;
using System.Text.Json.Serialization;

namespace Oire.MastoSharp.Models;

/// <summary>
/// A read marker: the last item of one timeline the user has read, which the server keeps so that
/// each of the user's clients can pick up where the user left off. Mastodon 3.0
/// (<see cref="Servers.ServerFeature.Markers"/>).
/// </summary>
public sealed record Marker {
    /// <summary>
    /// Gets the ID of the last item read: a status's ID in the home timeline, a notification's in
    /// the notifications.
    /// </summary>
    public string LastReadId { get; init => field = value ?? string.Empty; } = string.Empty;

    /// <summary>
    /// Gets the marker's version, which the server raises with each save, so a client can tell
    /// whether another client has moved the marker since it last read it.
    /// </summary>
    public int Version { get; init; }

    /// <summary>Gets when the marker was last saved.</summary>
    public DateTimeOffset UpdatedAt { get; init; }

    /// <summary>
    /// Gets how many items after the marker are unread, or <see langword="null"/> when the server
    /// did not say (Akkoma's and Pleroma's <c>pleroma.unread_count</c>, on the notifications'
    /// marker; not Mastodon's).
    /// </summary>
    [JsonIgnore]
    public int? UnreadCount =>
        PleromaObject is { ValueKind: JsonValueKind.Object } element
        && element.TryGetProperty("unread_count", out var count)
        && count.ValueKind == JsonValueKind.Number && count.TryGetInt32(out var value)
            ? value
            : null;

    /// <summary>
    /// Gets the <c>pleroma</c> object (Akkoma, Pleroma) as the wire has it, so a marker is written
    /// back with all of it, for <see cref="UnreadCount"/>; <see langword="null"/> when the server
    /// sent none.
    /// </summary>
    [JsonInclude]
    [JsonPropertyName("pleroma")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    internal JsonElement? PleromaObject { get; init; }
}
