using System.Text.Json.Serialization;

namespace Oire.MastoSharp.Api;

/// <summary>
/// One entry of <see cref="EditStatusBody.MediaAttributes"/>, made from
/// <see cref="MediaAttributeParameters"/>. A null member is left out, so the server keeps that
/// attribute.
/// </summary>
internal sealed record MediaAttributeBody {
    public string Id { get; init; } = string.Empty;

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Description { get; init; }

    /// <summary>The focal point as <c>x,y</c> in the invariant culture, as Mastodon reads it.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Focus { get; init; }
}
