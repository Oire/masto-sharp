using System.Text.Json.Serialization;

namespace Oire.MastoSharp.Api;

/// <summary>
/// The JSON body of <c>POST /api/v1/accounts/:id/mute</c>: whether to mute notifications too,
/// and the duration in whole seconds, left out for a mute that does not end.
/// </summary>
internal sealed record MuteBody {
    public bool Notifications { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public long? Duration { get; init; }
}
