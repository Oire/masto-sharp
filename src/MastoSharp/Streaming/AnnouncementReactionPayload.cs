using System.Text.Json.Serialization;
using Oire.MastoSharp.Json;

namespace Oire.MastoSharp.Streaming;

/// <summary>
/// The payload of an <c>announcement.reaction</c> event
/// (<c>{"name": "…", "count": 2, "announcement_id": "…"}</c>), which the parser turns into an
/// <see cref="AnnouncementReactionEvent"/>.
/// </summary>
internal sealed record AnnouncementReactionPayload {
    /// <summary>Gets the emoji, or <see langword="null"/> when the payload has none.</summary>
    public string? Name { get; init; }

    /// <summary>Gets how many users now react with the emoji.</summary>
    public int Count { get; init; }

    /// <summary>
    /// Gets the announcement's ID, read from a string or a number, or <see langword="null"/> when
    /// the payload has none.
    /// </summary>
    [JsonConverter(typeof(StringOrNumberConverter))]
    public string? AnnouncementId { get; init; }
}
