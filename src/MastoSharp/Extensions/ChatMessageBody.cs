using System.Text.Json.Serialization;

namespace Oire.MastoSharp.Extensions;

/// <summary>
/// The JSON body of <c>POST /api/v1/pleroma/chats/:id/messages</c>, made from
/// <see cref="ChatMessageParameters"/>. A null member is left out.
/// </summary>
internal sealed record ChatMessageBody {
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Content { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? MediaId { get; init; }
}
